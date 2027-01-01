#import <Cocoa/Cocoa.h>
int main(void) {
 @autoreleasepool {
  NSBundle *bundle = NSBundle.mainBundle;
  NSString *bin = [bundle.executablePath stringByDeletingLastPathComponent];
  NSTask *task = [[NSTask alloc] init];
  task.executableURL = [NSURL fileURLWithPath:[bin stringByAppendingPathComponent:@"node"]];
  task.currentDirectoryURL = bundle.resourceURL;
  task.arguments = @[@"server.cjs"];
  NSMutableDictionary *env = [NSProcessInfo.processInfo.environment mutableCopy];
  [env removeObjectsForKeys:@[@"NODE_OPTIONS", @"NODE_PATH"]];
  env[@"SHISHENG_BIN"] = bin;
  task.environment = env;
  NSError *error = nil;
  if ([task launchAndReturnError:&error]) {
   [task waitUntilExit];
   if (task.terminationStatus == 0) return 0;
  }
  if (!env[@"SHISHENG_TEST"]) {
   [NSApplication sharedApplication];
   NSAlert *alert = [NSAlert new];
   alert.messageText = @"拾声 AI 启动失败";
   alert.informativeText = error.localizedDescription ?: @"请检查影片文件夹权限，并重新安装完整的应用。";
   [alert runModal];
  }
  return 1;
 }
}
