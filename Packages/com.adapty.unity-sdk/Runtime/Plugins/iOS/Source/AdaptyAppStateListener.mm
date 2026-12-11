#import <Foundation/Foundation.h>
#include "AdaptyUnityPluginCallback.h"
#import "AppDelegateListener.h"
// Before the Swift header: Objective-C++ skips its `@import` lines, so a framework the header
// needs must be imported here. StoreKit is the one other Swift in UnityFramework is known to
// expose (Unity IAP 5: SKPaymentTransactionObserver).
#import <StoreKit/StoreKit.h>
#include "UnityFramework/UnityFramework-Swift.h"

@interface AdaptyApplicationStateListener : NSObject <AppDelegateListener>
+ (instancetype)sharedInstance;
@end

@implementation AdaptyApplicationStateListener

static AdaptyApplicationStateListener *_applicationStateListenerInstance = [[AdaptyApplicationStateListener alloc] init];

+ (instancetype)sharedInstance {
    return _applicationStateListenerInstance;
}

- (instancetype)init {
    self = [super init];

    if (self) {
        UnityRegisterAppDelegateListener(self);
    }

    return self;
}

- (void)dealloc {
    [[NSNotificationCenter defaultCenter] removeObserver:self];
}

- (void)applicationWillFinishLaunchingWithOptions:(NSNotification *)notification {
    [AdaptyUnityPlugin setup:^(NSString *_Nonnull type, NSString *_Nonnull data) {
        SendMessageToUnity(type, data);
    }];
}

@end
