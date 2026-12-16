// AltProxyFinder.m
#import "AltProxyFinder.h"
#import <CoreFoundation/CoreFoundation.h>
#import <CFNetwork/CFNetwork.h>

@implementation AltProxyFinder

+ (instancetype)shared {
    static AltProxyFinder *sharedInstance = nil;
    static dispatch_once_t onceToken;
    dispatch_once(&onceToken, ^{
        sharedInstance = [[AltProxyFinder alloc] init];
    });
    return sharedInstance;
}

- (NSString *)getProxyForDestinationUrl:(NSString *)destinationUrl destinationHost:(NSString *)destinationHost {
    NSLog(@"[AltProxyFinder] getProxyForDestinationUrl called");

    // CFNetworkCopySystemProxySettings follows the Copy rule; transfer it to ARC so it is released.
    NSDictionary *proxySettings = CFBridgingRelease(CFNetworkCopySystemProxySettings());
    if (!proxySettings) {
        NSLog(@"[AltProxyFinder] CFNetworkCopySystemProxySettings returned nil");
        return @"";
    }

    NSNumber *pacEnabled = proxySettings[@"ProxyAutoConfigEnable"];
    if ([pacEnabled intValue] == 1) {
        NSLog(@"[AltProxyFinder] PAC auto-configuration enabled");
        NSString *pacUrlString = proxySettings[@"ProxyAutoConfigURLString"];
        NSURL *pacUrl = pacUrlString ? [NSURL URLWithString:pacUrlString] : nil;
        if (pacUrl) {
            BOOL pacEvaluated = NO;
            NSString *pacProxyUrl = [self proxyFromPacUrl:pacUrl destinationUrl:destinationUrl evaluated:&pacEvaluated];
            if (pacEvaluated) {
                // The PAC script ran: skip the manual settings below, even for DIRECT ("").
                return pacProxyUrl;
            }
            NSLog(@"[AltProxyFinder] PAC lookup failed, falling back to the HTTP/HTTPS proxy settings");
        }
    }

    NSNumber *httpsEnable = proxySettings[@"HTTPSEnable"];
    if ([httpsEnable intValue] == 1 && [destinationUrl hasPrefix:@"https"]) {
        NSString *host = proxySettings[@"HTTPSProxy"];
        NSNumber *port = proxySettings[@"HTTPSPort"];
        if (host && port) {
            NSLog(@"[AltProxyFinder] HTTPS proxy found");
            // The proxy itself is reached over HTTP (CONNECT); the websocket client only accepts http:// proxy URIs.
            return [NSString stringWithFormat:@"http://%@:%@", host, port];
        }
    }

    NSNumber *httpEnable = proxySettings[@"HTTPEnable"];
    if ([httpEnable intValue] == 1) {
        NSString *host = proxySettings[@"HTTPProxy"];
        NSNumber *port = proxySettings[@"HTTPPort"];
        if (host && port) {
            NSLog(@"[AltProxyFinder] HTTP proxy found");
            return [NSString stringWithFormat:@"http://%@:%@", host, port];
        }
    }

    NSLog(@"[AltProxyFinder] No proxy found");
    return @"";
}

// Downloads the PAC file and runs it for destinationUrl. Waits at most
// kAltPacTimeoutSeconds for the download. Sets *evaluated to YES only when a
// successful response held a script that ran and returned at least one entry;
// the result is then the proxy URL, or "" for DIRECT. Anything else (timeout,
// HTTP error, HTML error page, broken script) leaves *evaluated NO, so the
// caller falls back to the manual proxy settings.
static const NSTimeInterval kAltPacTimeoutSeconds = 5.0;

- (NSString *)proxyFromPacUrl:(NSURL *)pacUrl destinationUrl:(NSString *)destinationUrl evaluated:(BOOL *)evaluated {
    *evaluated = NO;

    // A session that doesn't use the system proxy settings: the default session would
    // ask the system PAC service how to reach the PAC file itself, which is slow and
    // fails under BrowserStack Local (kCFNetworkAgentXPCMessageTypePACQuery errors).
    NSURLSessionConfiguration *config = [NSURLSessionConfiguration ephemeralSessionConfiguration];
    config.connectionProxyDictionary = @{};
    config.timeoutIntervalForRequest = kAltPacTimeoutSeconds;
    config.timeoutIntervalForResource = kAltPacTimeoutSeconds;
    NSURLSession *session = [NSURLSession sessionWithConfiguration:config];

    __block NSData *pacData = nil;
    dispatch_semaphore_t semaphore = dispatch_semaphore_create(0);
    NSURLSessionDataTask *task = [session dataTaskWithURL:pacUrl completionHandler:^(NSData *data, NSURLResponse *response, NSError *error) {
        NSInteger status = [response isKindOfClass:[NSHTTPURLResponse class]] ? ((NSHTTPURLResponse *)response).statusCode : 200;
        if (error) {
            NSLog(@"[AltProxyFinder] PAC fetch error: %@", error);
        } else if (status < 200 || status > 299) {
            NSLog(@"[AltProxyFinder] PAC URL returned HTTP %ld, ignoring", (long)status);
        } else {
            pacData = data;
        }
        dispatch_semaphore_signal(semaphore);
    }];
    [task resume];

    // A little longer than the session timeout, so the session normally reports the timeout itself.
    long timedOut = dispatch_semaphore_wait(semaphore, dispatch_time(DISPATCH_TIME_NOW, (int64_t)((kAltPacTimeoutSeconds + 1.0) * NSEC_PER_SEC)));
    if (timedOut) {
        NSLog(@"[AltProxyFinder] PAC fetch timed out");
        [task cancel];
        [session invalidateAndCancel];
        return @"";
    }
    [session finishTasksAndInvalidate];

    if (!pacData) {
        return @"";
    }

    // PAC files aren't always UTF-8; Latin-1 accepts any byte sequence.
    NSString *pacContent = [[NSString alloc] initWithData:pacData encoding:NSUTF8StringEncoding]
        ?: [[NSString alloc] initWithData:pacData encoding:NSISOLatin1StringEncoding];
    pacContent = [pacContent stringByTrimmingCharactersInSet:[NSCharacterSet whitespaceAndNewlineCharacterSet]];
    NSString *start = [[pacContent substringToIndex:MIN((NSUInteger)32, pacContent.length)] lowercaseString];
    if (pacContent.length == 0 || [start hasPrefix:@"<!doctype html"] || [start hasPrefix:@"<html"]) {
        NSLog(@"[AltProxyFinder] PAC URL returned no script or HTML, ignoring");
        return @"";
    }

    NSURL *destination = [NSURL URLWithString:destinationUrl];
    if (!destination) {
        return @"";
    }

    CFErrorRef scriptError = NULL;
    CFArrayRef proxyArray = CFNetworkCopyProxiesForAutoConfigurationScript((__bridge CFStringRef)pacContent, (__bridge CFURLRef)destination, &scriptError);
    if (scriptError || !proxyArray || CFArrayGetCount(proxyArray) == 0) {
        NSLog(@"[AltProxyFinder] PAC script could not be run or returned no entries, ignoring: %@", (__bridge NSError *)scriptError);
        if (scriptError) CFRelease(scriptError);
        if (proxyArray) CFRelease(proxyArray);
        return @"";
    }

    *evaluated = YES;
    NSString *proxyUrl = @"";
    // Only the first entry is used, as before; DIRECT or SOCKS give "" (no proxy).
    NSDictionary *proxy = (__bridge NSDictionary *)CFArrayGetValueAtIndex(proxyArray, 0);
    NSString *type = proxy[(NSString *)kCFProxyTypeKey];
    if ([type isEqualToString:(NSString *)kCFProxyTypeHTTP] || [type isEqualToString:(NSString *)kCFProxyTypeHTTPS]) {
        NSString *host = proxy[(NSString *)kCFProxyHostNameKey];
        NSNumber *port = proxy[(NSString *)kCFProxyPortNumberKey];
        if (host.length > 0 && [port intValue] != 0) {
            proxyUrl = [NSString stringWithFormat:@"http://%@:%@", host, port];
            NSLog(@"[AltProxyFinder] PAC proxy found");
        }
    }
    CFRelease(proxyArray);
    return proxyUrl;
}

@end
