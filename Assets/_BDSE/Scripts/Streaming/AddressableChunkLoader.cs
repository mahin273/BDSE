using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace BDSE.Streaming
{
    /// <summary>
    /// Manages async Addressables prefab loading/unloading keyed by 500 m ChunkCoord.
    /// Prevents duplicate loads and releases all handles cleanly on destroy.
    /// </summary>
    public sealed class AddressableChunkLoader : MonoBehaviour
    {
        [SerializeField] private string addressPrefix = "chunk_p1";

        private readonly Dictionary<ChunkCoord, AsyncOperationHandle<GameObject>> _handles =
            new Dictionary<ChunkCoord, AsyncOperationHandle<GameObject>>(32);

        private readonly Dictionary<ChunkCoord, GameObject> _instances =
            new Dictionary<ChunkCoord, GameObject>(32);

        private readonly List<ChunkCoord> _tempCoords = new List<ChunkCoord>(32);

        public string AddressPrefix => addressPrefix;
        public int ActiveHandleCount => _handles.Count;
        public int LoadedInstanceCount => _instances.Count;

        public void SetAddressPrefix(string prefix)
        {
            addressPrefix = prefix;
        }

        public string GetAddress(ChunkCoord coord)
        {
            return $"{addressPrefix}_{coord.X}_{coord.Z}";
        }

        public bool IsLoadedOrLoading(ChunkCoord coord)
        {
            return _handles.ContainsKey(coord);
        }

        public void RequestLoad(ChunkCoord coord, Transform parent, Vector3 localPosition)
        {
            if (_handles.ContainsKey(coord))
            {
                return;
            }

            string address = GetAddress(coord);
            AsyncOperationHandle<GameObject> handle = Addressables.LoadAssetAsync<GameObject>(address);
            _handles[coord] = handle;

            handle.Completed += op =>
            {
                if (!_handles.TryGetValue(coord, out AsyncOperationHandle<GameObject> current) || !current.Equals(handle))
                {
                    // Chunk was already unloaded while loading.
                    if (op.IsValid())
                    {
                        Addressables.Release(op);
                    }

                    return;
                }

                if (op.Status == AsyncOperationStatus.Succeeded && op.Result != null)
                {
                    GameObject instance = Instantiate(op.Result, parent);
                    instance.name = address;
                    instance.transform.localPosition = localPosition;
                    _instances[coord] = instance;
                }
                else
                {
                    _handles.Remove(coord);
                    if (op.IsValid())
                    {
                        Addressables.Release(op);
                    }
                }
            };
        }

        public void RequestUnload(ChunkCoord coord)
        {
            if (_instances.TryGetValue(coord, out GameObject instance))
            {
                _instances.Remove(coord);
                if (instance != null)
                {
                    Destroy(instance);
                }
            }

            if (_handles.TryGetValue(coord, out AsyncOperationHandle<GameObject> handle))
            {
                _handles.Remove(coord);
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
        }

        public void ReleaseAll()
        {
            _tempCoords.Clear();
            foreach (ChunkCoord coord in _handles.Keys)
            {
                _tempCoords.Add(coord);
            }

            for (int i = 0; i < _tempCoords.Count; i++)
            {
                RequestUnload(_tempCoords[i]);
            }
        }

        private void OnDestroy()
        {
            ReleaseAll();
        }
    }
}
