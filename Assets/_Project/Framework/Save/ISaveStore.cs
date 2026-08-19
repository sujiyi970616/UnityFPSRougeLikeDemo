namespace FPSRougeLike.Framework.Save
{
    /// <summary>
    /// 存档存储接口 —— 定义存档的读写操作。
    /// 实现可以是 PlayerPrefs、文件、云端等。
    /// </summary>
    public interface ISaveStore
    {
        /// <summary>保存字符串键值对。</summary>
        void SetString(string key, string value);
        /// <summary>读取字符串键值对。</summary>
        string GetString(string key, string defaultValue = "");

        /// <summary>保存整数。</summary>
        void SetInt(string key, int value);
        /// <summary>读取整数。</summary>
        int GetInt(string key, int defaultValue = 0);

        /// <summary>保存浮点数。</summary>
        void SetFloat(string key, float value);
        /// <summary>读取浮点数。</summary>
        float GetFloat(string key, float defaultValue = 0f);

        /// <summary>检查键是否存在。</summary>
        bool HasKey(string key);

        /// <summary>删除指定键。</summary>
        void DeleteKey(string key);

        /// <summary>删除所有存档数据。</summary>
        void DeleteAll();

        /// <summary>强制写入持久化存储。</summary>
        void Save();
    }
}
