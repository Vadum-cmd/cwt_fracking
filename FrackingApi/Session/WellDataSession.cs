using FrackingApi.Models;
using Microsoft.Extensions.Caching.Memory;

namespace FrackingApi.Session
{
    public class WellDataSession
    {
        private readonly IMemoryCache _cache;
        private static readonly TimeSpan SessionTtl = TimeSpan.FromMinutes(60);

        private static string FilesKey(string sessionId) => $"session:{sessionId}:files";
        private static string ConditionsKey(string sessionId) => $"session:{sessionId}:conditions";
        private static string RawFilesKey(string sessionId) => $"session:{sessionId}:rawfiles";
        private static string GammaKey(string sessionId) => $"session:{sessionId}:gamma";

        public WellDataSession(IMemoryCache cache)
        {
            _cache = cache;
        }

        public Dictionary<string, List<WellDataRecord>> GetFiles(string sessionId)
        {
            return _cache.GetOrCreate(FilesKey(sessionId), entry =>
            {
                entry.SlidingExpiration = SessionTtl;
                return new Dictionary<string, List<WellDataRecord>>();
            })!;
        }

        public Dictionary<string, byte[]> GetRawFiles(string sessionId)
        {
            return _cache.GetOrCreate(RawFilesKey(sessionId), entry =>
            {
                entry.SlidingExpiration = SessionTtl;
                return new Dictionary<string, byte[]>();
            })!;
        }

        public void AddRawFile(string sessionId, string fileName, byte[] data)
        {
            var files = GetRawFiles(sessionId);
            files[fileName] = data;
            _cache.Set(RawFilesKey(sessionId), files, new MemoryCacheEntryOptions
            {
                SlidingExpiration = SessionTtl
            });
        }

        public Dictionary<string, List<GammaRayRecord>> GetGammaFiles(string sessionId)
        {
            return _cache.GetOrCreate(GammaKey(sessionId), entry =>
            {
                entry.SlidingExpiration = SessionTtl;
                return new Dictionary<string, List<GammaRayRecord>>();
            })!;
        }

        public void AddGammaFile(string sessionId, string fileName, List<GammaRayRecord> records)
        {
            var files = GetGammaFiles(sessionId);
            files[fileName] = records;
            _cache.Set(GammaKey(sessionId), files, new MemoryCacheEntryOptions { SlidingExpiration = SessionTtl });
        }

        public void RemoveGammaFile(string sessionId, string fileName)
        {
            var files = GetGammaFiles(sessionId);
            files.Remove(fileName);
            _cache.Set(GammaKey(sessionId), files, new MemoryCacheEntryOptions { SlidingExpiration = SessionTtl });
        }

        public void SetFiles(string sessionId, Dictionary<string, List<WellDataRecord>> files)
        {
            _cache.Set(FilesKey(sessionId), files, new MemoryCacheEntryOptions
            {
                SlidingExpiration = SessionTtl
            });
        }

        public void AddFile(string sessionId, string fileName, List<WellDataRecord> records)
        {
            var files = GetFiles(sessionId);
            files[fileName] = records;
            SetFiles(sessionId, files);
        }

        public void RemoveFile(string sessionId, string fileName)
        {
            var files = GetFiles(sessionId);
            files.Remove(fileName);
            SetFiles(sessionId, files);
        }

        public void ClearSession(string sessionId)
        {
            _cache.Remove(FilesKey(sessionId));
            _cache.Remove(ConditionsKey(sessionId));
        }

        public Dictionary<string, double>? GetFavorableConditions(string sessionId)
        {
            _cache.TryGetValue(ConditionsKey(sessionId), out Dictionary<string, double>? conditions);
            return conditions;
        }

        public void SetFavorableConditions(string sessionId, Dictionary<string, double> conditions)
        {
            _cache.Set(ConditionsKey(sessionId), conditions, new MemoryCacheEntryOptions
            {
                SlidingExpiration = SessionTtl
            });
        }
    }
}
