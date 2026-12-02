#import <Foundation/Foundation.h>
#import <TargetConditionals.h>

extern "C" int ClubClashHasLaunchArgument(const char *argument)
{
    if (argument == nullptr) return 0;
    NSString *flag = [NSString stringWithUTF8String:argument];
    return [[[NSProcessInfo processInfo] arguments] containsObject:flag] ? 1 : 0;
}

extern "C" int ClubClashIsSimulator()
{
    return TARGET_OS_SIMULATOR;
}
