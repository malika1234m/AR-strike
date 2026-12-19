#import <UIKit/UIKit.h>
extern UIViewController *UnityGetGLViewController(void);
extern "C" void StrikeShare(const char *text) {
    NSString *message = [NSString stringWithUTF8String:text];
    dispatch_async(dispatch_get_main_queue(), ^{
        UIViewController *view = UnityGetGLViewController();
        UIActivityViewController *sheet = [[UIActivityViewController alloc] initWithActivityItems:@[message] applicationActivities:nil];
        sheet.popoverPresentationController.sourceView = view.view;
        sheet.popoverPresentationController.sourceRect = CGRectMake(CGRectGetMidX(view.view.bounds), CGRectGetMaxY(view.view.bounds), 1, 1);
        [view presentViewController:sheet animated:YES completion:nil];
    });
}
