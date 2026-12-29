namespace Claudestrap.Integrations
{
    public sealed class AdBlocker
    {
        // Fast substring-match domains (no regex overhead for these)
        private readonly HashSet<string> _blockedDomains = new(StringComparer.OrdinalIgnoreCase)
        {
            // ── Google ads ──
            "doubleclick.net", "googlesyndication.com", "googleadservices.com",
            "pagead2.googlesyndication.com", "ad.doubleclick.net", "adclick.g.doubleclick.net",
            "www.googletagmanager.com/gtm", "www.googletagservices.com",

            // ── Major ad networks ──
            "amazon-adsystem.com", "serving-sys.com", "criteo.com", "criteo.net",
            "outbrain.com", "taboola.com", "adsrvr.org", "adnxs.com",
            "rubiconproject.com", "pubmatic.com", "openx.net", "casalemedia.com",
            "moatads.com", "adsafeprotected.com",

            // ── Tracking / analytics ──
            "google-analytics.com", "googletagmanager.com", "hotjar.com",
            "mouseflow.com", "fullstory.com", "crazyegg.com", "optimizely.com",
            "kissmetrics.com", "mixpanel.com", "segment.io", "amplitude.com",
            "heap.io", "scorecardresearch.com", "quantserve.com",
            "bluekai.com", "exelator.com", "demdex.net",

            // ── Popup/popunder ad networks ──
            "popads.net", "popcash.net", "adcash.com", "propellerads.com",
            "clickadu.com", "trafficjunky.com", "exoclick.com", "adxpansion.com",
            "adzerk.net", "bidvertiser.com", "revcontent.com", "mgid.com",

            // ── Social media ad trackers ──
            "ads.linkedin.com", "ads.twitter.com", "analytics.twitter.com",
            "ads.pinterest.com", "tr.pinterest.com", "snap.ads.com",

            // ── AniWorld-specific junk ──
            "noozy.tv", "piccdn.net/blank-728x90",
            "propellerpops.com",

            // ── Mining / malware ──
            "coinimp.com", "coinhive.com", "cryptoloot.com", "minero.cc",
            "webmine.cz", "coin-have.com", "jsecoin.com",
        };

        // Additional patterns that need partial matching
        private readonly string[] _partialMatches =
        {
            "aniw.gif",
            "popunder",
            "trafficfactory",
        };

        public bool ShouldBlock(string url)
        {
            // Fast path: check domain against hash set
            foreach (var domain in _blockedDomains)
            {
                if (url.Contains(domain, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            // Partial match patterns (fewer of these, rare hit)
            foreach (var pattern in _partialMatches)
            {
                if (url.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }

    }
}
