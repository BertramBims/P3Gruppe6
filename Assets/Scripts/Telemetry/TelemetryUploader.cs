using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Sends the saved sessions to the Google Sheet, and keeps trying while the player is offline.
/// There is one in the menu and one in the battle scene, so it doesn't have to survive a scene change:
/// what one didn't finish, the other sends again. The sheet replaces a session it already has.
/// </summary>
public class TelemetryUploader : MonoBehaviour
{
    [SerializeField] private TelemetrySettings settings;

    [Tooltip("Seconds between looking for something to send. A running session is updated this often too, so one that's never finished still counts.")]
    [SerializeField, Min(10f)] private float interval = 120f;

    [SerializeField, Min(5)] private int timeoutSeconds = 30;

    private bool isRequested;

    // What the script in the Google Sheet answers.
    [Serializable]
    private class Reply
    {
        public bool ok;
        public string error = "";
    }

    private void OnEnable()
    {
        StartCoroutine(Run());
    }

    /// <summary>Sends right away instead of waiting for the next interval.</summary>
    public void SendNow()
    {
        isRequested = true;
    }

    private IEnumerator Run()
    {
        while (true)
        {
            isRequested = false;

            if (TelemetryPlayer.HasAgreed && settings != null && settings.SheetUrl.Length > 0)
            {
                yield return SendPending();
            }

            // Real time, because the game is paused in the setup menu.
            float nextTime = Time.realtimeSinceStartup + interval;

            while (!isRequested && Time.realtimeSinceStartup < nextTime)
            {
                yield return null;
            }
        }
    }

    private IEnumerator SendPending()
    {
        foreach (string id in SessionStore.GetPendingIds())
        {
            string json = SessionStore.ReadPending(id);
            if (json == null) continue;

            using UnityWebRequest request = new UnityWebRequest(settings.SheetUrl, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = timeoutSeconds;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                // Probably offline, so the other files wouldn't get through either.
                Debug.LogWarning($"Telemetry: not sent, will try again later ({request.error}).");
                yield break;
            }

            Reply reply = ReadReply(request.downloadHandler.text);

            if (reply.ok)
            {
                SessionStore.MarkSent(id, json);
            }
            else
            {
                Debug.LogWarning($"Telemetry: the Google Sheet didn't accept session {id}: {reply.error}");
            }
        }
    }

    // When the link is wrong or not public, Google answers with a web page instead of JSON.
    private static Reply ReadReply(string text)
    {
        try
        {
            Reply reply = JsonUtility.FromJson<Reply>(text);
            if (reply != null) return reply;
        }
        catch (ArgumentException)
        {
            // Handled below.
        }

        return new Reply { error = "unexpected answer. Check the link, and that 'Who has access' is 'Anyone'." };
    }
}
