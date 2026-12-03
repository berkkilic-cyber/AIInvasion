// Small iOS helpers for Robovore. Called from Privacy.cs.
#import <Foundation/Foundation.h>
#import <AppTrackingTransparency/AppTrackingTransparency.h>

typedef void (*RobovoreTrackingCallback)(int status);

extern "C" {

// Shows Apple's "allow tracking?" prompt the first time, then calls back on the main
// thread either way. The app must be on screen or iOS shows nothing.
void RobovoreRequestTracking(RobovoreTrackingCallback callback)
{
    [ATTrackingManager requestTrackingAuthorizationWithCompletionHandler:^(ATTrackingManagerAuthorizationStatus status) {
        dispatch_async(dispatch_get_main_queue(), ^{
            if (callback) callback((int)status);
        });
    }];
}

// 1 for a build installed from Xcode or TestFlight, 0 for one from the App Store.
int RobovoreIsSandbox(void)
{
    NSURL *receipt = [[NSBundle mainBundle] appStoreReceiptURL];
    if (receipt == nil) return 1;
    return [[receipt lastPathComponent] isEqualToString:@"sandboxReceipt"] ? 1 : 0;
}

// Reads a string the consent form saved in the app's defaults. Unity frees the result.
char *RobovoreDefaultsString(const char *key)
{
    NSString *value = nil;
    if (key) value = [[NSUserDefaults standardUserDefaults] stringForKey:[NSString stringWithUTF8String:key]];
    const char *text = value ? [value UTF8String] : "";
    char *copy = (char *)malloc(strlen(text) + 1);
    strcpy(copy, text);
    return copy;
}

// The region set on the device, as two letters ("TR"), or "" if there is none. Unity frees the result.
char *RobovoreRegion(void)
{
    NSString *value = [[NSLocale currentLocale] countryCode];
    const char *text = value ? [value UTF8String] : "";
    char *copy = (char *)malloc(strlen(text) + 1);
    strcpy(copy, text);
    return copy;
}

}
