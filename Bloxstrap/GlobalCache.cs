using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace Claudestrap.AppData
{
    public static class GlobalCache
    {
        public static readonly ConcurrentDictionary<string, string?> ServerLocation = new();
    }
}
