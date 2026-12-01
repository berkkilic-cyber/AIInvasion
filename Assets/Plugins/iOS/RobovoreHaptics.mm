// Haptic taps for Robovore. Called from Haptics.cs.
// style: 0 light, 1 medium, 2 heavy, 3 success.
#import <UIKit/UIKit.h>

extern "C" void RobovoreHaptic(int style)
{
    dispatch_async(dispatch_get_main_queue(), ^{
        if (style == 3)
        {
            UINotificationFeedbackGenerator *generator = [[UINotificationFeedbackGenerator alloc] init];
            [generator notificationOccurred:UINotificationFeedbackTypeSuccess];
            return;
        }

        UIImpactFeedbackStyle impact = UIImpactFeedbackStyleLight;
        if (style == 1) impact = UIImpactFeedbackStyleMedium;
        else if (style == 2) impact = UIImpactFeedbackStyleHeavy;

        UIImpactFeedbackGenerator *generator = [[UIImpactFeedbackGenerator alloc] initWithStyle:impact];
        [generator impactOccurred];
    });
}
