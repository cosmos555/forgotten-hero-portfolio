using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CustomDictionary
{
    [System.Serializable]
    public class SerializableDictionary<TKey, TValue> : Dictionary<TKey, TValue>, ISerializationCallbackReceiver
    {

        [System.Serializable]
        public class InspectorData{
            public TKey key;
            public TValue value;

            public InspectorData(TKey key, TValue value)
            {
                this.key = key;
                this.value = value;
            }
        }

        public List<InspectorData> g_InspectorData;

        public SerializableDictionary()
        {
            g_InspectorData = new List<InspectorData>();
            SyncInspectorFromDictionary();
        }
        /// <summary>
        /// 새로운 키-값 쌍을 추가하고 인스펙터를 업데이트합니다
        /// </summary>
        /// <param name="key">추가할 키</param>
        /// <param name="value">추가할 값</param>
        public new void Add(TKey key, TValue value)
        {
            base.Add(key, value);
            SyncInspectorFromDictionary();
        }
        /// <summary>
        /// 키-값 쌍을 제거하고 인스펙터를 업데이트합니다
        /// </summary>
        /// <param name="key">제거할 키</param>
        public new void Remove(TKey key)
        {
            base.Remove(key);
            SyncInspectorFromDictionary();
        }

        public void OnBeforeSerialize()
        {
        }
        /// <summary>
        /// 딕셔너리에서 인스펙터 데이터를 동기화합니다
        /// </summary>
        public void SyncInspectorFromDictionary()
        {
            g_InspectorData.Clear();

            foreach (KeyValuePair<TKey, TValue> pair in this)
            {
                g_InspectorData.Add(new InspectorData(pair.Key, pair.Value));
            }
        }

        /// <summary>
        /// 인스펙터 데이터에서 딕셔너리를 동기화합니다
        /// </summary>
        public void SyncDictionaryFromInspector()
        {
            // 기존 딕셔너리 항목들을 지웁니다
            foreach (var key in Keys.ToList())
            {
                base.Remove(key);
            }

            for (int i = 0; i < g_InspectorData.Count; i++)
            {
                // 중복 키를 확인합니다
                if (this.ContainsKey(g_InspectorData[i].key))
                {
                    Debug.LogError("딕셔너리에서 중복 키가 발견되었습니다.");
                    break;
                }
                base.Add(g_InspectorData[i].key, g_InspectorData[i].value);
            }
        }

        public void OnAfterDeserialize()
        {
            SyncDictionaryFromInspector();
        }
    }
}