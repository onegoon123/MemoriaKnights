using UnityEngine;
using UnityEngine.Localization.Settings;

namespace Utils
{
    public static class LocalizationUtils
    {
        private const string TableName = "Localization Table";

        public static string Get(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key)) return key;

            var op = LocalizationSettings.StringDatabase.GetLocalizedStringAsync(TableName, key, args);
            if (op.IsDone)
            {
                return op.Result;
            }

            Debug.LogError($"Localization : key({key})를 찾을 수 없습니다.");
            return key;
        }

        // 간단한 동기 래퍼 (테이블이 로드되어 있다고 가정)
        public static string GetSync(string key, params object[] args)
        {
            if (string.IsNullOrEmpty(key)) return key;

            try
            {
                return LocalizationSettings.StringDatabase.GetLocalizedString(TableName, key, args);
            }
            catch
            {
                return key;
            }
        }
    }
}
