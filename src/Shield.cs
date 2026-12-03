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

        public static readonly string[] YouTubeBlockedPaths = new[]
        {
            "/api/stats/ads", "/pagead/", "/ptracking", "/get_midroll_info",
            "/youtubei/v1/player/ad_break", "/pcs/activeview"
        };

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

            if (IsPopunderOrAdRedirect(requestUrl))
            {
                BlockedCountTotal++;
                return true;
            }

            // Allow YouTube's instream ad_status.js check so playback doesn't stall
            if (reqHost == "static.doubleclick.net" && reqPathAndQuery.StartsWith("/instream/ad_status.js", StringComparison.OrdinalIgnoreCase))
                return false;

            // YouTube specific ad endpoints
            if (reqHost == "youtube.com" || reqHost.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var ytPath in YouTubeBlockedPaths)
                {
                    if (reqPathAndQuery.StartsWith(ytPath, StringComparison.OrdinalIgnoreCase))
                    {
                        BlockedCountTotal++;
                        return true;
                    }
                }
                if (reqPathAndQuery.StartsWith("/api/stats/qoe?", StringComparison.OrdinalIgnoreCase) &&
                    reqPathAndQuery.IndexOf("adformat=", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    BlockedCountTotal++;
                    return true;
                }
            }

            bool pageIsYt = pageHost == "youtube.com" || pageHost.EndsWith(".youtube.com", StringComparison.OrdinalIgnoreCase) ||
                            pageHost == "youtube-nocookie.com" || pageHost.EndsWith(".youtube-nocookie.com", StringComparison.OrdinalIgnoreCase);
            if (pageIsYt &&
                (reqHost == "imasdk.googleapis.com" || ((reqHost == "google.com" || reqHost.EndsWith(".google.com", StringComparison.OrdinalIgnoreCase)) && reqPathAndQuery.StartsWith("/pagead/"))))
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

        // Fast, lightweight in-page Shield:
        // 1. YouTube instant ad-skipper
        // 2. Hardened window.open popup/popunder blocker (blocks unsolicited, blank, and ad popups)
        // 3. Synthetic off-screen <a target="_blank">.click() popunder blocker
        // 4. Capture-phase invisible clickjack overlay buster (removes transparent trap layers over buttons)
        // 5. Lightweight interstitial/ad-modal & scroll-lock cleaner (throttled, zero lag)
        public static string GetStartupScript()
        {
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

  var host = (location.hostname || '').toLowerCase();
  var isCoreApp = /(^|\.)(youtube\.com|youtu\.be|google\.com|github\.com|microsoft\.com|live\.com|office\.com|discord\.com|twitch\.tv|notion\.so|figma\.com|slack\.com)$/.test(host);

  // 1. YouTube fast ad skipper
  if (host.indexOf('youtube.com') >= 0) {
    var held = new WeakMap();
    function look(event) {
      var video = event.target;
      if (!(video instanceof HTMLVideoElement)) return;
      var player = video.closest('.html5-video-player');
      var ad = !!player && player.classList.contains('ad-showing');
      var was = held.get(video);
      try {
        if (ad) {
          if (!was) {
            was = { muted: video.muted, rate: video.playbackRate };
            held.set(video, was);
            video.muted = true;
          }
          if (video.playbackRate !== 16) video.playbackRate = 16;
          var skipBtn = document.querySelector('.ytp-ad-skip-button, .ytp-ad-skip-button-modern, .ytp-skip-ad-button');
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

  if (location.protocol !== 'http:' && location.protocol !== 'https:') return;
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
