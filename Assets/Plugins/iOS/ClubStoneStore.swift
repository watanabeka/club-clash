import Foundation
import StoreKit

private struct StoneStorePrice: Encodable {
    let productId: String
    let price: String
}

private struct StoneStoreEvent: Encodable {
    let kind: String
    var productId: String? = nil
    var transactionId: String? = nil
    var quantity: Int? = nil
    var owned: Bool? = nil
    var products: [StoneStorePrice]? = nil
}

private final class StoneStoreEvents: @unchecked Sendable {
    static let shared = StoneStoreEvents()
    private var queue: [String] = []
    private let lock = NSLock()

    func emit(_ event: StoneStoreEvent) {
        guard let data = try? JSONEncoder().encode(event),
              let json = String(data: data, encoding: .utf8) else { return }
        lock.lock()
        queue.append(json)
        lock.unlock()
    }

    func next() -> UnsafeMutablePointer<CChar>? {
        lock.lock()
        defer { lock.unlock() }
        return queue.isEmpty ? nil : strdup(queue.removeFirst())
    }
}

@MainActor
private final class StoneStore {
    static let shared = StoneStore()
    private let events = StoneStoreEvents.shared
    private var consumableIDs: Set<String> = []
    private var removeAdsID = ""
    private var entitlementRevision = 0
    private var products: [String: Product] = [:]
    private var unfinished: [UInt64: Transaction] = [:]
    private var listener: Task<Void, Never>?
    private var buying = false

    func start(consumables: Set<String>, removeAds: String) {
        guard listener == nil else { return }
        consumableIDs = consumables
        removeAdsID = removeAds
        listener = Task {
            for await update in Transaction.updates {
                deliver(update)
            }
        }
        Task { await refreshAdRemoval() }
        Task {
            for await transaction in Transaction.unfinished {
                deliver(transaction)
            }
        }
    }

    func refresh() async {
        do {
            let result = try await Product.products(for: consumableIDs.union([removeAdsID])).filter {
                consumableIDs.contains($0.id) ? $0.type == .consumable : $0.type == .nonConsumable
            }
            products = Dictionary(uniqueKeysWithValues: result.map { ($0.id, $0) })
            events.emit(.init(kind: "products", products: result.map { .init(productId: $0.id, price: $0.displayPrice) }))
        } catch {
            products.removeAll()
            events.emit(.init(kind: "productsUnavailable"))
        }
    }

    func buy(_ id: String) async {
        guard !buying, AppStore.canMakePayments, let product = products[id] else {
            events.emit(.init(kind: "purchaseUnavailable"))
            return
        }
        buying = true
        defer { buying = false }
        do {
            switch try await product.purchase() {
            case .success(let transaction):
                let delivered = deliver(transaction)
                events.emit(.init(kind: delivered ? "purchaseComplete" : "purchaseUnavailable"))
            case .pending:
                events.emit(.init(kind: "purchasePending"))
            case .userCancelled:
                events.emit(.init(kind: "purchaseCancelled"))
            @unknown default:
                events.emit(.init(kind: "purchaseUnavailable"))
            }
        } catch {
            events.emit(.init(kind: "purchaseUnavailable"))
        }
    }

    func restore() async {
        do {
            try await AppStore.sync()
            if await refreshAdRemoval() { events.emit(.init(kind: "restoreComplete")) }
            else { events.emit(.init(kind: "restoreUnavailable")) }
        } catch {
            events.emit(.init(kind: "restoreUnavailable"))
        }
    }

    @discardableResult
    private func refreshAdRemoval() async -> Bool {
        let revision = entitlementRevision
        var owned = false
        for await result in Transaction.currentEntitlements {
            switch result {
            case .verified(let transaction) where transaction.productID == removeAdsID:
                owned = transaction.productType == .nonConsumable && transaction.revocationDate == nil
            case .unverified(let transaction, _) where transaction.productID == removeAdsID:
                return false
            default:
                continue
            }
            break
        }
        if revision == entitlementRevision { events.emit(.init(kind: "adRemoval", owned: owned)) }
        return true
    }

    @discardableResult
    private func deliver(_ verification: VerificationResult<Transaction>) -> Bool {
        guard case .verified(let transaction) = verification else { return false }
        if transaction.productID == removeAdsID && transaction.productType == .nonConsumable {
            entitlementRevision += 1
            let owned = transaction.revocationDate == nil
            events.emit(.init(kind: "adRemoval", owned: owned))
            Task { await transaction.finish() }
            return owned
        }
        guard consumableIDs.contains(transaction.productID),
              transaction.productType == .consumable, transaction.revocationDate == nil else { return false }
        guard unfinished[transaction.id] == nil else { return true }
        unfinished[transaction.id] = transaction
        events.emit(.init(kind: "transaction", productId: transaction.productID,
                          transactionId: String(transaction.id), quantity: transaction.purchasedQuantity))
        return true
    }

    func finish(_ id: UInt64) async {
        guard let transaction = unfinished.removeValue(forKey: id) else { return }
        await transaction.finish()
    }
}

@_cdecl("ClubStoneStoreStart")
public func clubStoneStoreStart(_ products: UnsafePointer<CChar>?, _ removeAdsProduct: UnsafePointer<CChar>?) {
    guard let products, let removeAdsProduct else { return }
    let ids = Set(String(cString: products).split(separator: ",").map(String.init))
    let removeAds = String(cString: removeAdsProduct)
    Task { @MainActor in StoneStore.shared.start(consumables: ids, removeAds: removeAds) }
}

@_cdecl("ClubStoneStoreRefresh")
public func clubStoneStoreRefresh() {
    Task { @MainActor in await StoneStore.shared.refresh() }
}

@_cdecl("ClubStoneStoreBuy")
public func clubStoneStoreBuy(_ product: UnsafePointer<CChar>?) {
    guard let product else { return }
    let id = String(cString: product)
    Task { @MainActor in await StoneStore.shared.buy(id) }
}

@_cdecl("ClubStoneStoreRestore")
public func clubStoneStoreRestore() {
    Task { @MainActor in await StoneStore.shared.restore() }
}

@_cdecl("ClubStoneStoreFinish")
public func clubStoneStoreFinish(_ transaction: UnsafePointer<CChar>?) {
    guard let transaction, let id = UInt64(String(cString: transaction)) else { return }
    Task { @MainActor in await StoneStore.shared.finish(id) }
}

@_cdecl("ClubStoneStoreNextEvent")
public func clubStoneStoreNextEvent() -> UnsafeMutablePointer<CChar>? {
    return StoneStoreEvents.shared.next()
}

@_cdecl("ClubStoneStoreFreeEvent")
public func clubStoneStoreFreeEvent(_ event: UnsafeMutablePointer<CChar>?) {
    free(event)
}
