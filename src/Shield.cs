using System;
using System.Collections.Generic;
using System.Linq;

namespace FindBrowser
{
    // High-performance Ad, Tracker, Popunder, Clickjack & Redirect Shield (strict C# 5)
    public static class Shield
    {
        public static int BlockedCountTotal = 0;
        public static readonly int SessionFingerprintSeed = new Random().Next(1000, 999999);

        // O(1) HashSet of ad networks, trackers, analytics, fingerprinters & malvertising hosts
        public static readonly HashSet<string> UnwantedDomains = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            // Major Ad Networks & Exchanges
            "doubleclick.net", "googlesyndication.com", "googleadservices.com",
            "googletagservices.com", "google-analytics.com", "googletagmanager.com",
            "adservice.google.com", "adtrafficquality.google", "fundingchoicesmessages.google.com",
            "amazon-adsystem.com", "adnxs.com", "adsrvr.org", "criteo.com", "criteo.net",
            "taboola.com", "taboolasyndication.com", "outbrain.com", "outbrainimg.com", "outbrain.org",
            "rubiconproject.com", "pubmatic.com", "openx.net", "casalemedia.com",
            "smartadserver.com", "sharethrough.com", "indexww.com", "bidswitch.net",
            "33across.com", "teads.tv", "moatads.com", "adroll.com", "revcontent.com",
            "mgid.com", "zergnet.com", "zemanta.com", "mediavine.com", "adthrive.com",
            "raptive.com", "ezoic.net", "ezoic.com", "nitropay.com", "playwire.com",
            "freestar.com", "snigelweb.com", "primis.tech", "connatix.com", "jwpltx.com",
            "yieldmo.com", "triplelift.com", "gumgum.com", "kargo.com", "lijit.com",
            "sovrn.com", "spotxchange.com", "springserve.com", "stickyadstv.com", "tidaltv.com",
            "tremorhub.com", "undertone.com", "vungle.com", "unityads.unity3d.com", "applovin.com",
            "ironsrc.com", "chartboost.com", "inmobi.com", "mopub.com", "smaato.net",
            "adcolony.com", "adform.net", "adition.com", "adkernel.com", "admanmedia.com",
            "admixer.net", "adocean.pl", "adrecover.com", "adsafeprotected.com",
            "doubleverify.com", "integralads.com", "iasds01.com", "flashtalking.com",
            "serving-sys.com", "sizmek.com", "innovid.com", "celtra.com", "media.net",
            "contextweb.com", "pulsepoint.com", "sonobi.com", "rhythmone.com", "cpx.to",
            "intergient.com", "btloader.com", "ad-delivery.net", "mentorsticks.com",
            "dns-finder.com", "confiant-integrations.net", "zedo.com", "advertising.com",
            "adtech.de", "adtechus.com", "ads.yahoo.com", "gemini.yahoo.com",
            "pubfuture.com", "setupad.com", "venatusmedia.com", "vntsm.com", "aniview.com",
            "vidoomy.com", "smartclip.net", "seedtag.com", "justpremium.com", "360yield.com",
            "improvedigital.com", "districtm.io", "emxdgt.com", "yieldlove.com",
            "onetag-sys.com", "richaudience.com", "unruly.co", "adyoulike.com",
            "adblockanalytics.com", "blockthrough.com", "getadmiral.com", "admiral.com",
            "blockadblock.com", "fuckadblock.com", "detectadblock.com", "adback.co",
            "adshield.com", "ad-shield.io", "pagefair.com", "pagefair.net",
            "antiadblocksystems.com", "error-report.com", "uponit.com", "bidgear.com",
            "infolinks.com", "buysellads.com", "carbonads.net", "servedby-buysellads.com",
            "ethicalads.io", "revjet.com", "lkqd.net", "spotx.tv", "an.yandex.ru",
            "yastatic.net", "adfox.ru", "begun.ru", "ads.pubmatic.com", "prebid.org",

            // Popunder, Pop-up, Push-Spam & Redirect Ad Networks
            "popads.net", "popcash.net", "propellerads.com", "propellerclick.com", "propeller-tracking.com",
            "monetag.com", "alwingulla.com", "otieu.com", "glizauvo.net", "dolohen.com",
            "onclickalgo.com", "onclickads.net", "onclickmax.com", "onclickperformance.com",
            "onclicka.com", "onclckmn.com", "onclckds.com", "onclckbnr.com",
            "exoclick.com", "exosrv.com", "exdynsrv.com", "realsrv.com", "syndication.realsrv.com",
            "juicyads.com", "trafficjunky.net", "trafficjunky.com", "trafficstars.com", "tsdtocl.com",
            "trafficforce.com", "eroadvertising.com", "plugrush.com", "twinred.com",
            "adsterra.com", "adsterratools.com", "highperformanceformat.com", "topcreativeformat.com",
            "profitablegatecpm.com", "effectivegatecpm.com", "highrevenuegate.com", "wayfarerdaydream.com",
            "hilltopads.net", "hilltopads.com", "clickadu.com", "clickaine.com", "galaksion.com",
            "admaven.com", "ad-maven.com", "adcash.com", "acscdn.com", "acint.net",
            "bidvertiser.com", "revenuehits.com", "richads.com", "richpush.co", "evadav.com",
            "pushground.com", "rollerads.com", "daoad.com", "mondiad.com", "adspyglass.com",
            "adskeeper.com", "adskeeper.co.uk", "pushame.com", "pushwhy.com", "pushub.net",
            "notix.io", "izooto.com", "gravitec.net", "subscribers.com", "aimtell.com",
            "popunder.net", "popmyads.com", "popundertotal.com", "popunderjs.com",
            "betteradsystem.com", "cdnondemand.org", "cloudcloudfront.com", "d1z2jf7jlzjs58.cloudfront.net",
            "go2cloud.org", "hasoffers.com", "voluumtrk.com", "voluumtrk2.com", "bemobtrk.com",
            "binom.org", "redtrack.io", "keitaro.io", "clickdealer.com", "maxbounty.com",
            "cpagrip.com", "cpabuild.com", "ogads.com", "adworkmedia.com", "mylead.global",
            "adf.ly", "shorte.st", "sh.st", "ouo.io", "ouo.press", "bc.vc", "shrinkme.io",
            "exe.io", "fc.lc", "linkvertise.com", "loot-link.com", "lootdest.org",

            // Analytics, Telemetry & Session Replay
            "scorecardresearch.com", "quantserve.com", "quantcount.com", "chartbeat.com", "chartbeat.net",
            "hotjar.com", "hotjar.io", "mouseflow.com", "fullstory.com", "clarity.ms",
            "mixpanel.com", "amplitude.com", "segment.com", "segment.io", "logrocket.com",
            "logrocket.io", "crazyegg.com", "luckyorange.com", "inspectlet.com",
            "smartlook.com", "contentsquare.net", "quantummetric.com", "glassboxdigital.io",
            "heap.io", "heapanalytics.com", "kissmetrics.com", "pendo.io", "walkme.com",
            "optimizely.com", "vwo.com", "abtasty.com", "kameleoon.eu", "launchdarkly.com",
            "omtrdc.net", "demdex.net", "everesttech.net", "2o7.net", "adobedtm.com",
            "newrelic.com", "nr-data.net", "datadoghq.com", "browser-intake-datadoghq.com",
            "sentry.io", "bugsnag.com", "rollbar.com", "trackjs.com", "raygun.io",
            "cloudflareinsights.com", "app-measurement.com", "crashlyticsreports-pa.googleapis.com",
            "firebase-settings.crashlytics.com", "mc.yandex.ru", "top-fwz1.mail.ru",
            "counter.yadro.ru", "statcounter.com", "histats.com", "parsely.com",
            "pingdom.net", "rum-static.pingdom.net", "go-mpulse.net", "mpstat.us",

            // Fingerprinting & Identity / Data Brokers
            "fingerprintjs.com", "fpjs.io", "fpnpmcdn.net", "iovation.com", "threatmetrix.com",
            "bluekai.com", "krxd.net", "exelator.com", "rlcdn.com", "liveramp.com",
            "tapad.com", "agkn.com", "crwdcntrl.net", "lotame.com", "eyeota.net",
            "id5-sync.com", "uidapi.com", "sharedid.org", "intentiq.com", "zeotap.com",
            "permutive.com", "permutive.app", "narrativ.com", "skimresources.com",
            "viglink.com", "bounceexchange.com", "bouncex.net", "wunderkind.co",

            // Social Tracking Pixels & Marketing Automation
            "branch.io", "appsflyer.com", "adjust.com", "singular.net", "kochava.com",
            "analytics.tiktok.com", "business-api.tiktok.com", "mon.tiktokv.com",
            "connect.facebook.net", "pixel.facebook.com", "an.facebook.com",
            "ads-twitter.com", "analytics.twitter.com", "static.ads-twitter.com",
            "ads.linkedin.com", "px.ads.linkedin.com", "snap.licdn.com",
            "tr.snapchat.com", "sc-static.net", "ct.pinterest.com", "log.pinterest.com",
            "bat.bing.com", "ads.reddit.com", "alb.reddit.com", "events.redditmedia.com",
            "hs-analytics.net", "hs-scripts.com", "hsadspixel.net", "hs-banner.com",
            "marketo.net", "mktoresp.com", "pardot.com", "salesforceiq.com",
            "braze.com", "onesignal.com", "klaviyo.com", "drip.com", "intercom.io",
            "fls-na.amazon.com", "unagi.amazon.com", "fls-eu.amazon.com"
        };

        // O(1) HashSet of aggressive popunder, redirect & malvertising domains (blocked even on top-level nav / popups)
        public static readonly HashSet<string> PopunderAndRedirectHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "popads.net", "popcash.net", "propellerads.com", "propellerclick.com", "propeller-tracking.com",
            "monetag.com", "alwingulla.com", "otieu.com", "glizauvo.net", "dolohen.com",
            "onclickalgo.com", "onclickads.net", "onclickmax.com", "onclickperformance.com",
            "onclicka.com", "onclckmn.com", "onclckds.com", "onclckbnr.com",
            "exoclick.com", "exosrv.com", "exdynsrv.com", "realsrv.com", "syndication.realsrv.com",
            "juicyads.com", "trafficjunky.com", "trafficjunky.net", "trafficstars.com", "tsdtocl.com",
            "trafficforce.com", "eroadvertising.com", "plugrush.com", "twinred.com",
            "adsterra.com", "adsterratools.com", "highperformanceformat.com", "topcreativeformat.com",
            "profitablegatecpm.com", "effectivegatecpm.com", "highrevenuegate.com", "wayfarerdaydream.com",
            "hilltopads.net", "hilltopads.com", "clickadu.com", "clickaine.com", "galaksion.com",
            "admaven.com", "ad-maven.com", "adcash.com", "acscdn.com", "acint.net",
            "bidvertiser.com", "revenuehits.com", "richads.com", "richpush.co", "evadav.com",
            "pushground.com", "rollerads.com", "daoad.com", "mondiad.com", "adspyglass.com",
            "adskeeper.com", "adskeeper.co.uk", "pushame.com", "pushwhy.com", "pushub.net",
            "popunder.net", "popmyads.com", "popundertotal.com", "popunderjs.com",
            "mgid.com", "revcontent.com", "taboola.com", "outbrain.com", "zedo.com",
            "doubleclick.net", "googlesyndication.com", "googleadservices.com", "adnxs.com",
            "pubmatic.com", "rubiconproject.com", "criteo.com", "openx.net", "casalemedia.com",
            "smartadserver.com", "bidswitch.net", "adsrvr.org", "mediavine.com", "adthrive.com",
            "ezoic.net", "raptive.com", "adroll.com", "moatads.com",
            "voluumtrk.com", "voluumtrk2.com", "bemobtrk.com", "go2cloud.org", "hasoffers.com",
            "cpagrip.com", "cpabuild.com", "ogads.com", "adworkmedia.com"
        };

        // Fast third-party ad/tracker subdomain prefixes
        private static readonly string[] ThirdPartyAdSubdomainPrefixes = new[]
        {
            "ads.", "ad.", "adserver.", "adservice.", "adsrv.", "adtech.", "adsystem.",
            "pop.", "pops.", "popunder.", "popads.", "clk.", "click.", "clicks.",
            "track.", "tracker.", "tracking.", "trk.", "pixel.", "telemetry.",
            "metrics.", "analytics.", "beacon.", "banner.", "banners.", "promo.", "syndication."
        };

        // Fast third-party URL path/query signatures for ads & popunders
        private static readonly string[] ThirdPartyAdUrlTokens = new[]
        {
            "/pagead/", "/adserver/", "/adclick", "/popunder", "/clickunder",
            "/pop.js", "/pu.js", "/ads.js", "/adsbygoogle", "/prebid", "/vast.xml",
            "/vpaid", "/ima3.js", "/banner_ad", "/ad_unit", "/adunit", "/sponsored/",
            "clicktrack", "zoneid=", "popunder=", "ad_type=", "adformat="
        };

        public static readonly string[] CosmeticSlots = new[]
        {
            ".adsbygoogle", "ins.adsbygoogle", "[id^=\"google_ads_\"]",
            "[id^=\"div-gpt-ad\"]", "[id^=\"taboola-\"]", "#taboola-below-article",
            "[id^=\"outbrain_\"]", ".OUTBRAIN", "[id^=\"mgid\"]", ".mgbox",
            "iframe[src*=\"doubleclick.net\"]", "iframe[src*=\"googlesyndication\"]",
            "iframe[src*=\"amazon-adsystem\"]", "iframe[src*=\"adsterra\"]",
            "iframe[src*=\"exoclick\"]", "iframe[src*=\"popads\"]", "iframe[src*=\"propellerads\"]",
            "iframe[src*=\"trafficjunky\"]", "iframe[src*=\"juicyads\"]", "iframe[src*=\"hilltopads\"]",
            "iframe[src*=\"adserver\"]", "iframe[src*=\"/ads/\"]",
            ".ad-slot", ".ad-slot-container", ".top-banner-ad-container",
            ".ad-leaderboard", ".ad-billboard", ".ad-giga", ".ad-mpu", ".ad-mrec",
            ".ad-unit", ".adunit", ".adslot", ".dfp-ad", ".gpt-ad", ".w_ad",
            ".ad-banner", ".ad-wrapper", ".ad-container", ".ads-container",
            ".sticky-ad", ".ad-sticky", ".bottom-ad", ".footer-ad", ".sidebar-ad",
            ".sponsored-content", ".native-ad", "[data-ad-slot]", "[data-google-query-id]",
            ".fc-ab-root", ".adblock-modal", ".adblock-overlay", "#adblock-notice"
        };

        public static readonly string[] RedditSlots = new[]
        {
            "shreddit-ad-post", "shreddit-comments-page-ad", "shreddit-sidebar-ad",
            "shreddit-dynamic-ad-link", "comment-tree-ad", ".promotedlink"
        };

        // YouTube-specific feed/overlay ad containers (never hide #player-ads or ytd-enforcement-message-view-model, which triggers error 282054944)
        public static readonly string[] YouTubeSlots = new[]
        {
            "ytd-ad-slot-renderer", "ytd-in-feed-ad-layout-renderer",
            "ytd-promoted-sparkles-web-renderer", "ytd-promoted-sparkles-text-search-renderer",
            "ytd-promoted-video-renderer", "ytd-display-ad-renderer",
            "ytd-companion-slot-renderer", "ytd-action-companion-ad-renderer",
            "ytd-banner-promo-renderer", "ytd-statement-banner-renderer",
            "ytd-merch-shelf-renderer",
            "ytd-engagement-panel-section-list-renderer[target-id=\"engagement-panel-ads\"]",
            "#masthead-ad", ".ytp-ad-overlay-container",
            ".ytp-ad-message-container", ".ytd-mealbar-promo-renderer"
        };

        public static readonly string[] YouTubeBlockedPaths = new[]
        {
            "/api/stats/ads", "/pagead/", "/ptracking", "/get_midroll_info",
            "/youtubei/v1/player/ad_break", "/pcs/activeview"
        };

        // 1x1 transparent GIF returned for blocked ad/tracker images so img.onerror never triggers anti-adblock
        private static readonly byte[] TransparentGifBytes = new byte[]
        {
            0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00,
            0x00, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0x21, 0xF9, 0x04, 0x01, 0x00, 0x00, 0x00,
            0x00, 0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00, 0x02, 0x02,
            0x44, 0x01, 0x00, 0x3B
        };

        private static readonly byte[] EmptyBytes = new byte[0];
        private static readonly byte[] EmptyJsBytes = System.Text.Encoding.UTF8.GetBytes("/* */");
        private static readonly byte[] EmptyJsonBytes = System.Text.Encoding.UTF8.GetBytes("{}");
        private static readonly byte[] EmptyHtmlBytes = System.Text.Encoding.UTF8.GetBytes("<!doctype html><html><head></head><body></body></html>");

        private static readonly byte[] SurrogateAdStatusJs = System.Text.Encoding.UTF8.GetBytes(
            "window.google_ad_status=1;");

        private static readonly byte[] SurrogateAdsByGoogleJs = System.Text.Encoding.UTF8.GetBytes(
            "(function(){var a=window.adsbygoogle=window.adsbygoogle||[];a.loaded=true;a.push=function(){return 0;};})();");

        private static readonly byte[] SurrogateGptJs = System.Text.Encoding.UTF8.GetBytes(
            "(function(){var noop=function(){return slot;};var slot={addService:noop,clearCategoryExclusions:noop,clearTargeting:noop,defineSizeMapping:noop,get:function(){return null;},getAdUnitPath:function(){return '';},getAttributeKeys:function(){return [];},getCategoryExclusions:function(){return [];},getDomId:function(){return '';},getResponseInformation:function(){return null;},getSlotElementId:function(){return '';},getTargeting:function(){return [];},getTargetingKeys:function(){return [];},set:noop,setCategoryExclusion:noop,setClickUrl:noop,setCollapseEmptyDiv:noop,setForceSafeFrame:noop,setSafeFrameConfig:noop,setTargeting:noop,updateTargetingFromMap:noop};var pubads={addEventListener:function(){return pubads;},clear:function(){},clearCategoryExclusions:function(){return pubads;},clearTagForChildDirectedTreatment:function(){return pubads;},clearTargeting:function(){return pubads;},collapseEmptyDivs:function(){},defineOutOfPagePassback:function(){return slot;},definePassback:function(){return slot;},disableInitialLoad:function(){},display:function(){},enableAsyncRendering:function(){},enableSingleRequest:function(){},enableSyncRendering:function(){},enableVideoAds:function(){},get:function(){return null;},getAttributeKeys:function(){return [];},getSlots:function(){return [];},getTargeting:function(){return [];},getTargetingKeys:function(){return [];},isInitialLoadDisabled:function(){return true;},refresh:function(){},removeEventListener:function(){return false;},set:function(){return pubads;},setCategoryExclusion:function(){return pubads;},setCentering:function(){},setCookieOptions:function(){return pubads;},setForceSafeFrame:function(){return pubads;},setLocation:function(){return pubads;},setPrivacySettings:function(){return pubads;},setPublisherProvidedId:function(){return pubads;},setRequestNonPersonalizedAds:function(){return pubads;},setSafeFrameConfig:function(){return pubads;},setTagForChildDirectedTreatment:function(){return pubads;},setTargeting:function(){return pubads;},setVideoContent:function(){},updateCorrelator:function(){}};var g=window.googletag=window.googletag||{};g.apiReady=true;g.pubadsReady=true;g.pubads=function(){return pubads;};g.companionAds=function(){return {setRefreshUnfilledSlots:function(){}};};g.content=function(){return {setContent:function(){}};};g.defineSlot=function(){return slot;};g.defineOutOfPageSlot=function(){return slot;};g.destroySlots=function(){return true;};g.display=function(){};g.enableServices=function(){};g.getVersion=function(){return '20260101';};g.openConsole=function(){};g.setAdIframeTitle=function(){};g.sizeMapping=function(){var m={addSize:function(){return m;},build:function(){return [];}};return m;};var q=Array.isArray(g.cmd)?g.cmd.slice():[];g.cmd={push:function(f){try{if(typeof f==='function')f();}catch(e){}return 1;}};for(var i=0;i<q.length;i++){g.cmd.push(q[i]);}})();");

        private static readonly byte[] SurrogateImaJs = System.Text.Encoding.UTF8.GetBytes(
            "(function(){var g=window.google=window.google||{};if(g.ima)return;function Noop(){}Noop.prototype.addEventListener=function(){};Noop.prototype.removeEventListener=function(){};Noop.prototype.destroy=function(){};Noop.prototype.init=function(){};Noop.prototype.start=function(){};Noop.prototype.getCuePoints=function(){return [];};Noop.prototype.resize=function(){};Noop.prototype.setVolume=function(){};Noop.prototype.getVolume=function(){return 1;};Noop.prototype.contentComplete=function(){};Noop.prototype.requestAds=function(){};Noop.prototype.getSettings=function(){return {setVpaidMode:function(){},setLocale:function(){},setPlayerType:function(){},setPlayerVersion:function(){},setAutoPlayAdBreaks:function(){},setNumRedirects:function(){},setDisableCustomPlaybackForIOS10Plus:function(){}};};g.ima={AdDisplayContainer:Noop,AdsLoader:Noop,AdsManager:Noop,AdsRequest:Noop,AdsRenderingSettings:Noop,ImaSdkSettings:{VpaidMode:{DISABLED:0,ENABLED:1,INSECURE:2}},ViewMode:{NORMAL:'normal',FULLSCREEN:'fullscreen'},AdEvent:{Type:{ALL_ADS_COMPLETED:'allAdsCompleted',COMPLETE:'complete',CONTENT_PAUSE_REQUESTED:'contentPauseRequested',CONTENT_RESUME_REQUESTED:'contentResumeRequested',LOADED:'loaded',STARTED:'started'}},AdErrorEvent:{Type:{AD_ERROR:'adError'}},AdsManagerLoadedEvent:{Type:{ADS_MANAGER_LOADED:'adsManagerLoaded'}},settings:new Noop().getSettings()};})();");

        private static readonly byte[] SurrogateAnalyticsJs = System.Text.Encoding.UTF8.GetBytes(
            "(function(){var ga=window.ga=window.ga||function(){var a=arguments;var last=a[a.length-1];if(last&&typeof last==='object'&&typeof last.hitCallback==='function'){try{last.hitCallback();}catch(e){}}};ga.l=+new Date();ga.loaded=true;if(!window.gtag){window.dataLayer=window.dataLayer||[];window.gtag=function(){window.dataLayer.push(arguments);};}})();");

        private static readonly byte[] SurrogateAntiAdblockJs = System.Text.Encoding.UTF8.GetBytes(
            "(function(){window.canRunAds=true;window.isAdBlockActive=false;window.adblock=false;window.adBlockDetected=false;window.google_ad_status=1;var stub={on:function(d,f){if(!d&&typeof f==='function'){try{f();}catch(e){}}return stub;},onDetected:function(){return stub;},onNotDetected:function(f){if(typeof f==='function'){try{f();}catch(e){}}return stub;},check:function(){return false;},setOption:function(){return stub;},clearEvent:function(){return stub;}};window.fuckAdBlock=window.blockAdBlock=window.sniffAdBlock=stub;})();");

        // Returns a stealth 200 OK surrogate response instead of a detectable 403 block error
        public static void GetStealthResponse(string requestUrl, string resourceContextName, out int statusCode, out string reasonPhrase, out string contentType, out byte[] body)
        {
            statusCode = 200;
            reasonPhrase = "OK";
            string low = (requestUrl ?? "").ToLowerInvariant();
            string ctx = (resourceContextName ?? "").ToLowerInvariant();

            if (low.IndexOf("/instream/ad_status.js", StringComparison.Ordinal) >= 0)
            {
                contentType = "application/javascript; charset=utf-8";
                body = SurrogateAdStatusJs;
                return;
            }
            if (low.IndexOf("adsbygoogle", StringComparison.Ordinal) >= 0)
            {
                contentType = "application/javascript; charset=utf-8";
                body = SurrogateAdsByGoogleJs;
                return;
            }
            if (low.IndexOf("/tag/js/gpt.js", StringComparison.Ordinal) >= 0 || low.IndexOf("pubads_impl", StringComparison.Ordinal) >= 0)
            {
                contentType = "application/javascript; charset=utf-8";
                body = SurrogateGptJs;
                return;
            }
            if (low.IndexOf("ima3", StringComparison.Ordinal) >= 0 && low.IndexOf(".js", StringComparison.Ordinal) >= 0)
            {
                contentType = "application/javascript; charset=utf-8";
                body = SurrogateImaJs;
                return;
            }
            if (low.IndexOf("google-analytics.com/analytics.js", StringComparison.Ordinal) >= 0 ||
                low.IndexOf("googletagmanager.com/gtag/js", StringComparison.Ordinal) >= 0 ||
                low.IndexOf("googletagmanager.com/gtm.js", StringComparison.Ordinal) >= 0)
            {
                contentType = "application/javascript; charset=utf-8";
                body = SurrogateAnalyticsJs;
                return;
            }
            if (low.IndexOf("admiral", StringComparison.Ordinal) >= 0 ||
                low.IndexOf("blockadblock", StringComparison.Ordinal) >= 0 ||
                low.IndexOf("fuckadblock", StringComparison.Ordinal) >= 0 ||
                low.IndexOf("detectadblock", StringComparison.Ordinal) >= 0 ||
                low.IndexOf("/ads.js", StringComparison.Ordinal) >= 0)
            {
                contentType = "application/javascript; charset=utf-8";
                body = SurrogateAntiAdblockJs;
                return;
            }
            if (low.IndexOf("/youtubei/v1/player/ad_break", StringComparison.Ordinal) >= 0 ||
                low.IndexOf("/get_midroll_info", StringComparison.Ordinal) >= 0)
            {
                contentType = "application/json; charset=utf-8";
                body = EmptyJsonBytes;
                return;
            }
            if (ctx == "image" || low.EndsWith(".gif") || low.EndsWith(".png") || low.EndsWith(".jpg") || low.EndsWith(".webp"))
            {
                contentType = "image/gif";
                body = TransparentGifBytes;
                return;
            }
            if (ctx == "script" || low.IndexOf(".js?", StringComparison.Ordinal) >= 0 || low.EndsWith(".js"))
            {
                contentType = "application/javascript; charset=utf-8";
                body = EmptyJsBytes;
                return;
            }
            if (ctx == "stylesheet" || low.EndsWith(".css"))
            {
                contentType = "text/css; charset=utf-8";
                body = EmptyJsBytes;
                return;
            }
            if (ctx == "document")
            {
                contentType = "text/html; charset=utf-8";
                body = EmptyHtmlBytes;
                return;
            }
            if (ctx == "fetch" || ctx == "xmlhttprequest")
            {
                contentType = "application/json; charset=utf-8";
                body = EmptyJsonBytes;
                return;
            }
            contentType = "text/plain; charset=utf-8";
            body = EmptyBytes;
        }

        private static bool MatchesHostSet(HashSet<string> set, string host)
        {
            if (string.IsNullOrEmpty(host)) return false;
            if (set.Contains(host)) return true;
            int dot = host.IndexOf('.');
            while (dot > 0 && dot < host.Length - 1)
            {
                string sub = host.Substring(dot + 1);
                if (set.Contains(sub)) return true;
                dot = host.IndexOf('.', dot + 1);
            }
            return false;
        }

        public static bool IsSafeAuthOrCoreHost(string host)
        {
            if (string.IsNullOrEmpty(host)) return false;
            string h = host.ToLowerInvariant();
            return h.EndsWith("youtube.com") || h.EndsWith("youtu.be") || h.EndsWith("googlevideo.com") || h.EndsWith("ytimg.com") ||
                   h == "accounts.google.com" || h == "appleid.apple.com" || h == "login.microsoftonline.com" ||
                   h == "login.live.com" || h == "github.com" || h == "discord.com";
        }

        public static bool IsPopunderOrAdRedirect(string url)
        {
            if (!Store.Prefs.ShieldEnabled || string.IsNullOrWhiteSpace(url)) return false;
            Uri u;
            if (!Uri.TryCreate(url, UriKind.Absolute, out u)) return false;
            string h = u.Host.ToLowerInvariant();
            if (IsSafeAuthOrCoreHost(h)) return false;
            if (MatchesHostSet(PopunderAndRedirectHosts, h)) return true;
            string low = url.ToLowerInvariant();
            if (low.Contains("popunder") || low.Contains("clickunder") || low.Contains("clicktrack") ||
                low.Contains("/adclick") || low.Contains("adserver") ||
                (low.Contains("zoneid=") && (low.Contains("click") || low.Contains("pop") || low.Contains("redirect"))))
            {
                return true;
            }
            return false;
        }

        public static bool IsSuspiciousPopupUrl(string popupUrl, string pageUrl)
        {
            if (!Store.Prefs.ShieldEnabled) return false;
            if (string.IsNullOrWhiteSpace(popupUrl)) return true;
            string trimmed = popupUrl.Trim();
            if (trimmed.Equals("about:blank", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase))
                return true;

            if (IsPopunderOrAdRedirect(trimmed)) return true;

            Uri popUri;
            if (!Uri.TryCreate(trimmed, UriKind.Absolute, out popUri)) return false;
            string popHost = popUri.Host.ToLowerInvariant();
            if (IsSafeAuthOrCoreHost(popHost)) return false;
            if (MatchesHostSet(UnwantedDomains, popHost)) return true;

            // Check if popup is cross-domain with suspicious ad/affiliate/tracker subdomain or query
            string pageHost = "";
            Uri pageUri;
            if (!string.IsNullOrEmpty(pageUrl) && Uri.TryCreate(pageUrl, UriKind.Absolute, out pageUri))
                pageHost = pageUri.Host.ToLowerInvariant();

            string popDom = Store.RegistrableDomain(popHost);
            string pageDom = Store.RegistrableDomain(pageHost);
            if (!string.IsNullOrEmpty(pageDom) && !string.Equals(popDom, pageDom, StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 0; i < ThirdPartyAdSubdomainPrefixes.Length; i++)
                {
                    if (popHost.StartsWith(ThirdPartyAdSubdomainPrefixes[i], StringComparison.Ordinal))
                        return true;
                }
                string low = trimmed.ToLowerInvariant();
                if (low.Contains("aff_id=") || low.Contains("clickid=") || low.Contains("click_id=") ||
                    low.Contains("subid=") || low.Contains("offer_id=") || low.Contains("camp_id=") ||
                    low.Contains("/go.php") || low.Contains("/out.php") || low.Contains("/redir.php"))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsPaused(string pageHost)
        {
            if (string.IsNullOrEmpty(pageHost)) return false;
            string norm = Store.NormalizeHost(pageHost);
            return Store.Prefs.ShieldPausedHosts.Contains(norm, StringComparer.OrdinalIgnoreCase);
        }

        public static void TogglePause(string pageHost)
        {
            if (string.IsNullOrEmpty(pageHost)) return;
            string norm = Store.NormalizeHost(pageHost);
            var existing = Store.Prefs.ShieldPausedHosts.FirstOrDefault(h => string.Equals(h, norm, StringComparison.OrdinalIgnoreCase));
            if (existing != null)
                Store.Prefs.ShieldPausedHosts.Remove(existing);
            else
                Store.Prefs.ShieldPausedHosts.Add(norm);
            Store.SavePrefs();
        }

        public static bool ShouldBlockRequest(string requestUrl, string pageUrl)
        {
            if (!Store.Prefs.ShieldEnabled) return false;

            Uri reqUri;
            if (!Uri.TryCreate(requestUrl, UriKind.Absolute, out reqUri)) return false;
            string reqHost = reqUri.Host.ToLowerInvariant();
            string reqPathAndQuery = reqUri.PathAndQuery;

            string pageHost = "";
            Uri pageUri;
            if (!string.IsNullOrEmpty(pageUrl) && Uri.TryCreate(pageUrl, UriKind.Absolute, out pageUri))
                pageHost = pageUri.Host.ToLowerInvariant();

            if (IsPaused(pageHost)) return false;

            // On YouTube, let Google/YouTube network probes pass untouched so YouTube's anti-adblock detector never triggers;
            // YouTube ads are removed cleanly in-page via JSON pruning + instant skipper + feed cosmetic rules.
            bool pageIsYt = pageHost == "youtube.com" || pageHost.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase) ||
                            pageHost == "youtube-nocookie.com" || pageHost.EndsWith(".youtube-nocookie.com", StringComparison.OrdinalIgnoreCase);
            if (pageIsYt)
                return false;

            if (IsPopunderOrAdRedirect(requestUrl))
            {
                BlockedCountTotal++;
                return true;
            }

            // First-party requests are untouched for speed and site compatibility
            string reqDomain = Store.RegistrableDomain(reqHost);
            string pageDomain = Store.RegistrableDomain(pageHost);
            if (!string.IsNullOrEmpty(pageDomain) && string.Equals(reqDomain, pageDomain, StringComparison.OrdinalIgnoreCase))
                return false;

            // O(1) domain suffix lookup
            if (MatchesHostSet(UnwantedDomains, reqHost))
            {
                BlockedCountTotal++;
                return true;
            }

            // Fast third-party ad/tracker subdomain prefix check (skip safe core/CDN hosts)
            if (!IsSafeAuthOrCoreHost(reqHost))
            {
                for (int i = 0; i < ThirdPartyAdSubdomainPrefixes.Length; i++)
                {
                    if (reqHost.StartsWith(ThirdPartyAdSubdomainPrefixes[i], StringComparison.Ordinal))
                    {
                        BlockedCountTotal++;
                        return true;
                    }
                }

                // Fast third-party URL token check
                string lowPq = reqPathAndQuery.ToLowerInvariant();
                for (int i = 0; i < ThirdPartyAdUrlTokens.Length; i++)
                {
                    if (lowPq.IndexOf(ThirdPartyAdUrlTokens[i], StringComparison.Ordinal) >= 0)
                    {
                        BlockedCountTotal++;
                        return true;
                    }
                }
            }

            return false;
        }

        public static string GetCosmeticCssForHost(string host)
        {
            if (!Store.Prefs.ShieldEnabled || IsPaused(host)) return "";
            string h = Store.NormalizeHost(host);

            // On YouTube, use ONLY YouTube-specific ad/enforcement selectors so generic bait elements stay invisible to detectors
            if (h == "youtube.com" || h.EndsWith(".youtube.com") || h == "youtube-nocookie.com" || h.EndsWith(".youtube-nocookie.com"))
                return string.Join(", ", YouTubeSlots) + " { display: none !important; visibility: hidden !important; pointer-events: none !important; }";

            List<string> selectors = new List<string>(CosmeticSlots);

            if (h.EndsWith("reddit.com"))
                selectors.AddRange(RedditSlots);
            else if (h.EndsWith("as.com") || h.EndsWith("elpais.com"))
                selectors.Add(".ad");
            else if (h.EndsWith("theguardian.com"))
                selectors.Add(".top-fronts-banner-ad-container");
            else if (h.EndsWith("independent.co.uk") || h.EndsWith("the-independent.com"))
                selectors.Add("#billboard-wrapper");
            else if (h.EndsWith("cnn.com"))
                selectors.Add(".ad-slot-header__wrapper");
            else if (h.EndsWith("albumoftheyear.org"))
                selectors.Add(".headerAd, .homePageAdSquare");

            return string.Join(", ", selectors) + " { display: none !important; visibility: hidden !important; pointer-events: none !important; }";
        }

        // Fast, lightweight, stealth in-page Shield:
        // 1. YouTube stealth JSON pruner (adPlacements/playerAds/adSlots/enforcement) + modal auto-dismisser + SSAI fallback skipper
        // 2. General anti-adblock variable/stub defuser (satisfies common bait checks cleanly)
        // 3. Hardened window.open popup/popunder blocker (blocks unsolicited, blank, and ad popups)
        // 4. Synthetic off-screen <a target="_blank">.click() popunder blocker
        // 5. Capture-phase invisible clickjack overlay buster (removes transparent trap layers over buttons)
        // 6. Lightweight interstitial/ad-modal & scroll-lock cleaner (throttled, zero lag)
        public static string GetStartupScript()
        {
            return GetStartupScript(true, null);
        }

        public static string GetStartupScript(bool enabled, IEnumerable<string> pausedHosts)
        {
            var pausedArr = new System.Text.StringBuilder("[");
            if (pausedHosts != null)
            {
                bool first = true;
                foreach (var ph in pausedHosts)
                {
                    if (string.IsNullOrWhiteSpace(ph)) continue;
                    string clean = ph.Trim().ToLowerInvariant().Replace("\\", "\\\\").Replace("'", "\\'");
                    if (!first) pausedArr.Append(",");
                    pausedArr.Append("'").Append(clean).Append("'");
                    first = false;
                }
            }
            pausedArr.Append("]");

            return @"
(function() {
  if (!window.__officeSheet) {
    window.__officeSheet = function (id, css) {
      var all = window.__officeSheets || (window.__officeSheets = {});
      try {
        var made = all[id] || (all[id] = new CSSStyleSheet());
        made.replaceSync(css);
        var adopted = document.adoptedStyleSheets;
        if (adopted.indexOf(made) < 0) document.adoptedStyleSheets = adopted.concat([made]);
        return;
      } catch (e) {}
      var s = document.getElementById(id);
      if (!s) {
        s = document.createElement('style');
        s.id = id;
        (document.head || document.documentElement).appendChild(s);
      }
      s.textContent = css;
    };
  }

  if (" + (enabled ? "false" : "true") + @") return;

  var host = (location.hostname || '').toLowerCase();
  var normHost = host.indexOf('www.') === 0 ? host.slice(4) : host;
  var pausedHosts = " + pausedArr.ToString() + @";
  if (pausedHosts.indexOf(normHost) >= 0 || pausedHosts.indexOf(host) >= 0) return;

  var isCoreApp = /(^|\.)(youtube\.com|youtu\.be|google\.com|github\.com|microsoft\.com|live\.com|office\.com|discord\.com|twitch\.tv|notion\.so|figma\.com|slack\.com)$/.test(host);

  // 1. YouTube stealth ad & anti-adblock enforcement defuser (Proxy-based, preserves native signatures)
  if (host === 'youtube.com' || host.slice(-12) === '.youtube.com' || host === 'youtube-nocookie.com' || host.slice(-21) === '.youtube-nocookie.com') {
    if (!window.__findYtStealthInstalled) {
      window.__findYtStealthInstalled = true;
      try { window.google_ad_status = 1; } catch (e) {}

      // Neutralize YouTube's onAbnormalityDetected integrity check via native Proxy
      try {
        window.Promise.prototype.then = new Proxy(window.Promise.prototype.then, {
          apply: function(target, thisArg, args) {
            var fn = args && args[0];
            if (typeof fn === 'function') {
              try {
                if (Function.prototype.toString.call(fn).indexOf('onAbnormalityDetected') >= 0) {
                  args[0] = function() {};
                }
              } catch (e) {}
            }
            return Reflect.apply(target, thisArg, args);
          }
        });
      } catch (e) {}

      // Delete ONLY ad scheduling keys (never strip bkaEnforcementMessageViewModel / auxiliaryUi / EXPERIMENT_FLAGS, which triggers error 282054944)
      function pruneYt(obj) {
        if (!obj || typeof obj !== 'object') return obj;
        try {
          if ('adPlacements' in obj) delete obj.adPlacements;
          if ('playerAds' in obj) delete obj.playerAds;
          if ('adSlots' in obj) delete obj.adSlots;
          if (obj.playerResponse && typeof obj.playerResponse === 'object') {
            pruneYt(obj.playerResponse);
          }
        } catch (e) {}
        return obj;
      }

      function hasYtAdKeys(o) {
        return o && typeof o === 'object' && !Array.isArray(o) && (
          'adPlacements' in o || 'playerAds' in o || 'adSlots' in o || 'playerResponse' in o
        );
      }

      // Proxy JSON.parse (keeps native toString)
      try {
        JSON.parse = new Proxy(JSON.parse, {
          apply: function(target, thisArg, args) {
            var res = Reflect.apply(target, thisArg, args);
            if (hasYtAdKeys(res)) pruneYt(res);
            return res;
          }
        });
      } catch (e) {}

      // Proxy Response.prototype.json (keeps native toString)
      try {
        if (window.Response && Response.prototype && Response.prototype.json) {
          Response.prototype.json = new Proxy(Response.prototype.json, {
            apply: function(target, thisArg, args) {
              return Reflect.apply(target, thisArg, args).then(function(data) {
                if (hasYtAdKeys(data)) pruneYt(data);
                return data;
              });
            }
          });
        }
      } catch (e) {}

      // Auto-recovery for YouTube UNPLAYABLE ('Something went wrong') & SSAP ads (per uBO quick-fixes)
      var ytFallbackList = location.pathname.indexOf('/embed/') === 0 ? ['channel', 'eafg'] : ['channel', 'oaeb', 'eafg'];
      var ytFallbacks = ytFallbackList.slice();
      var ytBaseUa = null;
      var ytActiveMode = '';
      var ytLastReloadKey = '';

      function applyYtClientMode(mode) {
        ytActiveMode = mode || '';
        try {
          var cfg = window.ytcfg && window.ytcfg.data_ && window.ytcfg.data_.INNERTUBE_CONTEXT && window.ytcfg.data_.INNERTUBE_CONTEXT.client;
          if (!cfg || !cfg.userAgent) return;
          if (!ytBaseUa) ytBaseUa = cfg.userAgent;
          if (mode) {
            var m = ytBaseUa.match(/Mozilla\/5\.0 \([^)]+/);
            cfg.userAgent = m ? ytBaseUa.replace(m[0], m[0] + '; ' + mode) : ytBaseUa;
          } else {
            cfg.userAgent = ytBaseUa;
          }
        } catch (e) {}
      }

      // Proxy JSON.stringify to inject clean fallback params only when recovering from UNPLAYABLE
      try {
        JSON.stringify = new Proxy(JSON.stringify, {
          apply: function(target, thisArg, args) {
            try {
              var obj = args && args[0];
              if (ytActiveMode && obj && typeof obj === 'object' && obj.attestationRequest && obj.context && obj.context.client) {
                var ua = obj.context.client.userAgent || '';
                if (ua.indexOf('channel') >= 0 && obj.context.client.clientName === 'WEB') {
                  obj.context.client.clientScreen = 'CHANNEL';
                }
                if (ua.indexOf('oaeb') >= 0) {
                  obj.params = 'oAEBogYBLg';
                } else if (ua.indexOf('eafg') >= 0) {
                  obj.params = 'eAFgAQ';
                }
                if (obj.playbackContext && obj.playbackContext.contentPlaybackContext && typeof obj.playbackContext.contentPlaybackContext.referer === 'string') {
                  obj.playbackContext.contentPlaybackContext.referer = obj.playbackContext.contentPlaybackContext.referer.replace(/(?:#reloadxhr)?$/, '#reloadxhr');
                }
              }
            } catch (e) {}
            return Reflect.apply(target, thisArg, args);
          }
        });
      } catch (e) {}

      var ytCleanQueued = false;
      function checkYtPlayerAndPopups() {
        ytCleanQueued = false;
        try {
          // Prune initial player response in-place if present
          if (window.ytInitialPlayerResponse && hasYtAdKeys(window.ytInitialPlayerResponse)) {
            pruneYt(window.ytInitialPlayerResponse);
          }

          // Recover automatically if YouTube shows UNPLAYABLE / ERROR ('Something went wrong' / 282054944) or SSAP ad
          var isWatch = location.href.indexOf('/watch?') >= 0 || location.href.indexOf('/embed/') >= 0;
          if (!isWatch) {
            ytFallbacks = ytFallbackList.slice();
            ytLastReloadKey = '';
            return;
          }
          var player = document.getElementById('movie_player');
          if (!player || typeof player.getPlayerResponse !== 'function') return;
          var resp = player.getPlayerResponse();
          var stats = typeof player.getStatsForNerds === 'function' ? player.getStatsForNerds() : null;
          var prog = typeof player.getProgressState === 'function' ? player.getProgressState() : null;

          if (stats && stats.debug_info && stats.debug_info.indexOf('SSAP, AD') === 0 && prog && prog.duration > 0) {
            try { player.seekTo(prog.duration); } catch (e) {}
            return;
          }

          function revealYtPlayer() {
            try {
              var changed = false;
              var errScreen = document.getElementById('error-screen');
              if (errScreen && getComputedStyle(errScreen).display !== 'none') {
                errScreen.setAttribute('hidden', '');
                errScreen.style.setProperty('display', 'none', 'important');
                changed = true;
              }
              var enfNodes = document.querySelectorAll('ytd-enforcement-message-view-model, yt-playability-error-supported-renderers');
              for (var i = 0; i < enfNodes.length; i++) {
                var dlg = enfNodes[i].closest('tp-yt-paper-dialog');
                if (dlg) {
                  try { dlg.removeAttribute('opened'); } catch (e) {}
                  dlg.style.setProperty('display', 'none', 'important');
                  changed = true;
                }
                if (getComputedStyle(enfNodes[i]).display !== 'none') {
                  enfNodes[i].style.setProperty('display', 'none', 'important');
                  changed = true;
                }
              }
              var bds = document.querySelectorAll('tp-yt-iron-overlay-backdrop');
              for (var b = 0; b < bds.length; b++) {
                try { bds[b].style.setProperty('display', 'none', 'important'); } catch (e) {}
              }
              var wf = document.querySelector('ytd-watch-flexy');
              if (wf) {
                if (wf.hasAttribute('player-unavailable')) { wf.removeAttribute('player-unavailable'); changed = true; }
                if (wf.hasAttribute('unavailable')) { wf.removeAttribute('unavailable'); changed = true; }
              }
              var ids = ['player-container-outer', 'player-container-inner', 'player-container', 'ytd-player', 'movie_player', 'player-full-bleed-container'];
              for (var p = 0; p < ids.length; p++) {
                var pel = document.getElementById(ids[p]);
                if (!pel) continue;
                if (pel.hasAttribute('hidden')) { pel.removeAttribute('hidden'); changed = true; }
                if (pel.style.display === 'none') { pel.style.removeProperty('display'); changed = true; }
                if (getComputedStyle(pel).display === 'none') {
                  pel.style.setProperty('display', 'block', 'important');
                  changed = true;
                }
              }
              if (changed) {
                if (document.documentElement) document.documentElement.style.removeProperty('overflow');
                if (document.body) document.body.style.removeProperty('overflow');
                try { window.dispatchEvent(new Event('resize')); } catch (e) {}
              }
            } catch (e) {}
          }

          var mainVid = document.querySelector('video.html5-main-video');
          var isVidPlaying = !!(mainVid && (!mainVid.paused || mainVid.currentTime > 0) && mainVid.readyState >= 2);
          var enfEl = document.querySelector('ytd-enforcement-message-view-model');
          var hasVisibleEnf = !!(enfEl && getComputedStyle(enfEl).display !== 'none' && enfEl.offsetHeight > 0);
          var errScreenEl = document.getElementById('error-screen');
          var errVisible = !!(errScreenEl && getComputedStyle(errScreenEl).display !== 'none' && errScreenEl.offsetHeight > 0);

          if (isVidPlaying && (hasVisibleEnf || errVisible)) {
            revealYtPlayer();
            return;
          }

          // Never trigger loadVideoById while a video is already playing or while the tab is hidden/backgrounded
          if (isVidPlaying || document.hidden) return;

          var psStatus = resp && resp.playabilityStatus && resp.playabilityStatus.status;
          if (psStatus === 'UNPLAYABLE' || psStatus === 'ERROR' || hasVisibleEnf) {
            var errScr = resp && resp.playabilityStatus && resp.playabilityStatus.errorScreen;
            var hasCaptcha = !!(errScr && errScr.playerErrorMessageRenderer && errScr.playerErrorMessageRenderer.playerCaptchaViewModel);
            var errStr = '';
            try {
              errStr = JSON.stringify(errScr || '').toLowerCase();
            } catch (e) {}
            var isAbBlock = hasVisibleEnf ||
              errStr.indexOf('3037019') >= 0 ||
              errStr.indexOf('web_page_type_unknown') >= 0 ||
              errStr.indexOf('something went wrong') >= 0 ||
              errStr.indexOf('282054944') >= 0 ||
              errStr.indexOf('ad blocker') >= 0 ||
              errStr.indexOf('terms of service') >= 0 ||
              errStr.indexOf('allowlist') >= 0 ||
              errStr.indexOf('enforcement') >= 0;
            if (!hasCaptcha && isAbBlock) {
              var vidId = (new URLSearchParams(location.search).get('v')) || (resp && resp.videoDetails && resp.videoDetails.videoId);
              if (vidId && ytFallbacks.length > 0) {
                var nextMode = ytFallbacks.shift();
                var reloadKey = vidId + ':' + nextMode;
                if (reloadKey !== ytLastReloadKey) {
                  ytLastReloadKey = reloadKey;
                  var startSec = (resp && resp.playerConfig && resp.playerConfig.playbackStartConfig && resp.playerConfig.playbackStartConfig.startSeconds) || parseInt(new URLSearchParams(location.search).get('t') || '0', 10) || 0;
                  applyYtClientMode(nextMode);
                  try { player.loadVideoById(vidId, startSec); } catch (e) {}
                  setTimeout(revealYtPlayer, 250);
                  setTimeout(revealYtPlayer, 800);
                }
              }
            }
          }
        } catch (e) {}
      }
      function scheduleYtClean() {
        if (ytCleanQueued) return;
        ytCleanQueued = true;
        setTimeout(checkYtPlayerAndPopups, 150);
      }
      document.addEventListener('DOMContentLoaded', scheduleYtClean, { once: true });
      window.addEventListener('yt-navigate-finish', function() {
        ytFallbacks = ytFallbackList.slice();
        ytLastReloadKey = '';
        applyYtClientMode('');
        scheduleYtClean();
      });
      try {
        var ytMo = new MutationObserver(scheduleYtClean);
        ytMo.observe(document.documentElement || document, { childList: true, subtree: true });
      } catch (e) {}

      // Fallback SSAI fast ad-skipper + ensure player is visible when video starts playing
      var held = new WeakMap();
      function look(event) {
        var video = event.target;
        if (!(video instanceof HTMLVideoElement)) return;
        if ((event.type === 'playing' || event.type === 'timeupdate') && !video.paused && video.readyState >= 2) {
          var es = document.getElementById('error-screen');
          if (es && getComputedStyle(es).display !== 'none') {
            scheduleYtClean();
          }
        }
        var player = video.closest('.html5-video-player');
        var ad = !!player && (player.classList.contains('ad-showing') || player.classList.contains('ad-interrupting'));
        var was = held.get(video);
        try {
          if (ad) {
            if (!was) {
              was = { muted: video.muted, rate: video.playbackRate };
              held.set(video, was);
              video.muted = true;
            }
            if (isFinite(video.duration) && video.duration > 0.5 && video.duration < 600 && video.currentTime < video.duration - 0.15) {
              try { video.currentTime = video.duration - 0.1; } catch (e) {}
            }
            if (video.playbackRate !== 16) video.playbackRate = 16;
            var skipBtn = document.querySelector('.ytp-ad-skip-button, .ytp-ad-skip-button-modern, .ytp-skip-ad-button, button[id^=""skip-button""]');
            if (skipBtn) skipBtn.click();
          } else if (was) {
            held.delete(video);
            video.playbackRate = was.rate;
            video.muted = was.muted;
          }
        } catch (e) {}
      }
      ['playing', 'timeupdate', 'durationchange', 'emptied'].forEach(function (type) {
        document.addEventListener(type, look, true);
      });
    }
  }

  if (location.protocol !== 'http:' && location.protocol !== 'https:') return;

  // 2. General anti-adblock property defuser (satisfies common detection checks without breaking pages)
  if (!isCoreApp && !window.__findAntiDetectInstalled) {
    window.__findAntiDetectInstalled = true;
    try {
      if (typeof window.canRunAds === 'undefined') window.canRunAds = true;
      if (typeof window.isAdBlockActive === 'undefined') window.isAdBlockActive = false;
      if (typeof window.google_ad_status === 'undefined') window.google_ad_status = 1;
    } catch (e) {}
  }
  if (window.__findAntiPopupInstalled) return;
  window.__findAntiPopupInstalled = true;

  var badUrlRe = /(popads|popcash|propellerads|monetag|onclicka|onclickalgo|exoclick|exosrv|realsrv|juicyads|trafficjunky|trafficstars|adsterra|highperformanceformat|profitablegatecpm|effectivegatecpm|highrevenuegate|hilltopads|clickadu|galaksion|admaven|adcash|revenuehits|richads|evadav|pushground|rollerads|adspyglass|doubleclick|googlesyndication|googleadservices|taboola|outbrain|mgid|revcontent|popunder|clickunder|clicktrack|adclick|adserver|zoneid=|aff_id=|offer_id=)/i;
  var authUrlRe = /(accounts\.google\.com|appleid\.apple\.com|login\.microsoftonline\.com|login\.live\.com|oauth|\/login|\/signin|\/auth)/i;
  var lastTrustedClick = 0;

  // Dummy window stub returned to blocked window.open calls so ad scripts don't retry
  function makeStubWin() {
    return { closed: false, close: function(){}, focus: function(){}, blur: function(){}, postMessage: function(){}, location: { href: '', replace: function(){}, assign: function(){} }, document: { write: function(){}, close: function(){} } };
  }

  // 2. Capture-phase click guard: track real user clicks & vaporize invisible clickjack overlays
  document.addEventListener('pointerdown', function(e) {
    if (e.isTrusted) lastTrustedClick = Date.now();
  }, true);

  document.addEventListener('click', function(e) {
    if (e.isTrusted) lastTrustedClick = Date.now();
    if (isCoreApp || !e.isTrusted) return;
    try {
      var el = e.target;
      if (!(el instanceof Element)) return;
      var cur = el;
      for (var depth = 0; depth < 4 && cur && cur !== document.body && cur !== document.documentElement; depth++, cur = cur.parentElement) {
        var cs = getComputedStyle(cur);
        var pos = cs.position;
        var op = parseFloat(cs.opacity || '1');
        var zi = parseInt(cs.zIndex || '0', 10) || 0;
        var rect = cur.getBoundingClientRect();
        var coversLarge = rect.width >= window.innerWidth * 0.45 && rect.height >= window.innerHeight * 0.35;
        var isTransparentTrap = (pos === 'fixed' || pos === 'absolute') && (op <= 0.08 || (cs.backgroundColor === 'rgba(0, 0, 0, 0)' && cs.backgroundImage === 'none' && (cur.textContent || '').trim().length === 0 && !cur.querySelector('video,canvas,img,input,button')));
        var isAnchorTrap = cur.tagName === 'A' && cur.target === '_blank' && (op <= 0.1 || (coversLarge && (cur.textContent || '').trim().length === 0));
        if (isAnchorTrap || (isTransparentTrap && (coversLarge || zi >= 9999))) {
          e.preventDefault();
          e.stopImmediatePropagation();
          cur.remove();
          return;
        }
        // Also block direct click on known ad/redirect links
        if (cur.tagName === 'A' && cur.href && badUrlRe.test(cur.href)) {
          e.preventDefault();
          e.stopImmediatePropagation();
          return;
        }
      }
    } catch (err) {}
  }, true);

  // 3. Hardened window.open blocker
  try {
    var origOpen = window.open;
    window.open = function(url, name, specs) {
      try {
        var s = url ? String(url).trim() : '';
        if (authUrlRe.test(s)) return origOpen.apply(window, arguments);
        // Block unsolicited popups, blank popunder shells, and ad/redirect URLs
        if (!s || s === 'about:blank' || s.indexOf('javascript:') === 0) return makeStubWin();
        if (badUrlRe.test(s)) return makeStubWin();
        if (Date.now() - lastTrustedClick > 1200) return makeStubWin();
        // On non-core sites, block cross-origin window.open with popup feature specs (classic popunder)
        if (!isCoreApp && specs && /width=|height=|left=|top=/i.test(String(specs))) {
          try {
            var u = new URL(s, location.href);
            if (u.hostname !== location.hostname) return makeStubWin();
          } catch (e2) {}
        }
      } catch (e) {}
      return origOpen.apply(window, arguments);
    };
  } catch (e) {}

  // 4. Block synthetic off-screen <a target='_blank'>.click() popunders
  try {
    var origAnchorClick = HTMLAnchorElement.prototype.click;
    HTMLAnchorElement.prototype.click = function() {
      try {
        var href = this.href || '';
        if (badUrlRe.test(href)) return;
        // Allow genuine downloads (download attr, blob:, data:) and same-origin clicks
        var isDownload = this.hasAttribute('download') || href.indexOf('blob:') === 0 || href.indexOf('data:') === 0;
        if (!isCoreApp && !isDownload && this.target === '_blank') {
          var disconnected = !this.isConnected;
          var u = href ? new URL(href, location.href) : null;
          var crossOrigin = u && u.hostname !== location.hostname;
          if (crossOrigin && (disconnected || Date.now() - lastTrustedClick > 1000)) {
            return;
          }
        }
      } catch (e) {}
      return origAnchorClick.apply(this, arguments);
    };
  } catch (e) {}

  // 5. Lightweight throttled interstitial / unclosable ad-overlay & scroll-lock cleaner
  if (!isCoreApp) {
    var cleanScheduled = false;
    function cleanOverlays() {
      cleanScheduled = false;
      try {
        // Remove <meta http-equiv='refresh'> tags pointing to cross-domain ad/redirect URLs
        var metas = document.querySelectorAll('meta[http-equiv=""refresh"" i]');
        for (var m = 0; m < metas.length; m++) {
          var content = metas[m].getAttribute('content') || '';
          if (badUrlRe.test(content)) metas[m].remove();
        }
        // Remove full-screen fixed ad/interstitial overlays with huge z-index and unlock scroll
        var removedAny = false;
        var fixedEls = document.querySelectorAll('div[style*=""fixed""], section[style*=""fixed""], aside[style*=""fixed""], iframe[style*=""fixed""], [class*=""interstitial"" i], [id*=""interstitial"" i], [class*=""popunder"" i], [class*=""ad-overlay"" i], [class*=""adblock"" i]');
        for (var i = 0; i < fixedEls.length; i++) {
          var el = fixedEls[i];
          var cs = getComputedStyle(el);
          if (cs.position !== 'fixed' && cs.position !== 'absolute') continue;
          var zi = parseInt(cs.zIndex || '0', 10) || 0;
          var r = el.getBoundingClientRect();
          var isHuge = r.width >= window.innerWidth * 0.7 && r.height >= window.innerHeight * 0.6;
          var clsId = ((el.className || '') + ' ' + (el.id || '')).toLowerCase();
          var looksAdModal = /(interstitial|popunder|ad-overlay|adblock|ad-modal|overlay-ad|fc-ab-root)/.test(clsId) ||
            (el.tagName === 'IFRAME' && isHuge && badUrlRe.test(el.src || '')) ||
            (isHuge && zi >= 99999 && /disable.*ad.?block|turn off.*ad.?block|skip ad|advertisement/i.test((el.textContent || '').slice(0, 300)));
          if (looksAdModal) {
            el.remove();
            removedAny = true;
          }
        }
        if (removedAny) {
          if (document.documentElement) document.documentElement.style.setProperty('overflow', 'auto', 'important');
          if (document.body) document.body.style.setProperty('overflow', 'auto', 'important');
        }
      } catch (e) {}
    }
    function scheduleClean() {
      if (cleanScheduled) return;
      cleanScheduled = true;
      setTimeout(cleanOverlays, 250);
    }
    if (document.readyState === 'loading') {
      document.addEventListener('DOMContentLoaded', scheduleClean, { once: true });
    } else {
      scheduleClean();
    }
    try {
      var mo = new MutationObserver(scheduleClean);
      mo.observe(document.documentElement || document, { childList: true, subtree: true });
    } catch (e) {}
  }
})();";
        }

        // Brave-style per-session deterministic anti-fingerprinting ("Farbling")
        public static string GetAntiFingerprintingScript(int seed)
        {
            return @"
(function() {
  try {
    if (window.__searchFarbleInstalled) return;
    if (location.protocol !== 'http:' && location.protocol !== 'https:') return;
    window.__searchFarbleInstalled = true;

    var baseSeed = " + seed + @";
    var host = (location.hostname || '');
    var h = baseSeed;
    for (var i = 0; i < host.length; i++) {
      h = ((h << 5) - h + host.charCodeAt(i)) | 0;
    }
    function nextNoise(idx) {
      var x = Math.sin(h + idx * 12.9898) * 43758.5453;
      return x - Math.floor(x);
    }

    var origGetImageData = CanvasRenderingContext2D.prototype.getImageData;
    CanvasRenderingContext2D.prototype.getImageData = function(sx, sy, sw, sh) {
      var img = origGetImageData.apply(this, arguments);
      try {
        if (img && img.data && img.data.length >= 16 && img.data.length <= 262144) {
          var d = img.data;
          var step = Math.max(4, Math.floor(d.length / 16) * 4);
          for (var p = 0; p < d.length; p += step) {
            var delta = nextNoise(p + sx + sy) > 0.5 ? 1 : -1;
            d[p] = Math.max(0, Math.min(255, d[p] + delta));
          }
        }
      } catch (e) {}
      return img;
    };

    if (window.AudioBuffer && AudioBuffer.prototype.getChannelData) {
      var origGetChannelData = AudioBuffer.prototype.getChannelData;
      AudioBuffer.prototype.getChannelData = function() {
        var data = origGetChannelData.apply(this, arguments);
        try {
          if (data && data.length > 0 && !data.__searchFarbled) {
            Object.defineProperty(data, '__searchFarbled', { value: true, enumerable: false });
            var stride = Math.max(1, Math.floor(data.length / 32));
            for (var i = 0; i < data.length; i += stride) {
              data[i] = data[i] + (nextNoise(i) - 0.5) * 1e-7;
            }
          }
        } catch (e) {}
        return data;
      };
    }

    try {
      var hc = (nextNoise(1) > 0.5) ? 8 : 4;
      Object.defineProperty(Navigator.prototype, 'hardwareConcurrency', { get: function() { return hc; }, configurable: true });
    } catch (e) {}
    try {
      Object.defineProperty(Navigator.prototype, 'deviceMemory', { get: function() { return 8; }, configurable: true });
    } catch (e) {}
    try {
      if (Navigator.prototype.getBattery) {
        Navigator.prototype.getBattery = function() {
          return Promise.resolve({ charging: true, chargingTime: 0, dischargingTime: Infinity, level: 1, addEventListener: function(){}, removeEventListener: function(){} });
        };
      }
    } catch (e) {}

    if (navigator.sendBeacon) {
      var origBeacon = navigator.sendBeacon.bind(navigator);
      navigator.sendBeacon = function(url, data) {
        try {
          var u = new URL(String(url), location.href);
          if (u.hostname !== location.hostname && /(doubleclick|google-analytics|googletagmanager|clarity\.ms|hotjar|mixpanel|amplitude|segment|fullstory|mouseflow|sentry|datadoghq|newrelic|nr-data|facebook\.net|tiktok|taboola|outbrain)/i.test(u.hostname)) {
            return true;
          }
        } catch (e) {}
        return origBeacon(url, data);
      };
    }
  } catch (e) {}
})();";
        }
    }
}
