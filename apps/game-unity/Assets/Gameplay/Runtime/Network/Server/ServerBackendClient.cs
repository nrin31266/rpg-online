#if UNITY_SERVER || UNITY_EDITOR
using System;
using System.Collections;
using System.Text;
using HuyenLo.Probes.Online;
using UnityEngine;
using UnityEngine.Networking;

namespace HuyenLo.Probes.Network
{
    internal static class ServerBackendClient
    {
        [Serializable] internal sealed class Claim
        {
            public string serverInstanceId = OnlineConfig.ServerInstanceId;
            public string ticketId;
            public long characterId;
        }
        [Serializable] internal sealed class Lease
        {
            public long characterId, sessionGeneration;
        }
        [Serializable] internal sealed class Heartbeat
        {
            public string serverInstanceId = OnlineConfig.ServerInstanceId;
            public Lease[] leases;
        }
        [Serializable] internal sealed class Release
        {
            public string serverInstanceId = OnlineConfig.ServerInstanceId;
            public long characterId, sessionGeneration;
            public Checkpoint finalCheckpoint;
        }
        [Serializable] internal sealed class Checkpoint
        {
            public long characterId, sessionGeneration, checkpointSeq;
            public int hp, mp;
            public float safeX, safeY;
            public string mapId;
        }
        // Response fields populated by JsonUtility.
#pragma warning disable CS0649
        [Serializable] internal sealed class Core { public long id, revision, gold; public bool resetUsed, mpTutorialArmed, mpTutorialCompleted; public int exp, journey; public string name; public int headIndex, level, classId, classChosenLevel, outfitId; }
        [Serializable] internal sealed class Attributes { public int str, vit, intl, agi, unspent; }
        [Serializable] internal sealed class Quest { public string questId, stateJson; public int state, activeGroup; }
        [Serializable] internal sealed class Right
        {
            public string id, questId, source, mapId, templateId;
            public float x, y;
        }
        [Serializable] internal sealed class FoodEffect
        {
            public string templateId;
            internal static float RemainingSeconds(long expiry, long now) =>
                Mathf.Clamp((expiry - now) / 1000f, 0, 1800);
            public long expiresAtMs;
        }
        [Serializable] internal sealed class Aggregate
        {
            public long sessionGeneration;
            public Core character;
            public FoodEffect food;
            public Attributes attributes;
            public InventoryEntry[] items;
            public Quest[] quests;
            public Right[] rights;
            public string[] unlockFlags;
            public int[] skillIds;
            public Checkpoint checkpoint;
        }
        [Serializable] internal sealed class Ack { public int renewed; public bool ok; public long checkpointSeq, sessionGeneration; }
#pragma warning restore CS0649

        internal sealed class Post<T> where T : class
        {
            public T response;
            public long status;
            public string errorCode;
            public bool Permanent => status >= 400 && status < 500 && status != 429 && status != 408;
            public IEnumerator Send(string route, object payload)
            {
                using var req = new UnityWebRequest(OnlineConfig.ApiBaseUrl.TrimEnd('/') + "/internal/v1/" + route, payload == null ? "GET" : "POST");
                if (payload != null) req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload)));
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("X-Server-Secret", OnlineConfig.InternalServerSecret);
                req.timeout = 7;
                req.redirectLimit = 0;
                yield return req.SendWebRequest();
                status = req.responseCode;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    try { string json = req.downloadHandler.text;
                        response = JsonUtility.FromJson<T>(payload == null ? "{\"rows\":" + json + "}" : json); }
                    catch (ArgumentException) { Debug.LogWarning("Malformed backend response: " + route); }
                }
                else if (status == 409 && req.downloadHandler.text.Contains("ALREADY_CLAIMED")) errorCode = "ALREADY_CLAIMED";
                else Debug.LogWarning($"Backend {route} HTTP {status}");
            }
        }
    }
}
#endif
