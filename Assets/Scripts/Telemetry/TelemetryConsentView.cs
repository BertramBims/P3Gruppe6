using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Asks the tester for their code and whether their data may be used. Opens by itself the first time,
/// and afterwards from the small playtest button, so they can change their mind.
/// </summary>
public class TelemetryConsentView : MonoBehaviour
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_InputField codeInput;
    [SerializeField] private TMP_Text errorText;

    [Header("Buttons")]
    [SerializeField] private Button agreeButton;
    [SerializeField] private Button declineButton;
    [SerializeField] private Button openFolderButton;
    [SerializeField] private Button openPanelButton;
    [SerializeField] private TMP_Text openPanelText;

    [Header("Texts")]
    [SerializeField] private string wrongCodeText = "Type the code you were given, e.g. P01.";
    [Tooltip("{0} = the tester's code.")]
    [SerializeField] private string agreedFormat = "Playtest: {0}";
    [SerializeField] private string declinedText = "Playtest: off";

    [Tooltip("Optional. Sends what is waiting as soon as the tester agrees.")]
    [SerializeField] private TelemetryUploader uploader;

    private void Awake()
    {
        agreeButton.onClick.AddListener(Agree);
        declineButton.onClick.AddListener(Decline);
        openFolderButton.onClick.AddListener(OpenFolder);
        openPanelButton.onClick.AddListener(Open);
    }

    private void Start()
    {
        if (TelemetryPlayer.HasBeenAsked) Close();
        else Open();
    }

    private void Open()
    {
        codeInput.text = TelemetryPlayer.Code;
        errorText.text = "";
        panel.SetActive(true);
    }

    private void Close()
    {
        panel.SetActive(false);
        openPanelText.text = TelemetryPlayer.HasAgreed ? string.Format(agreedFormat, TelemetryPlayer.Code) : declinedText;
    }

    private void Agree()
    {
        if (!TelemetryPlayer.TryAgree(codeInput.text))
        {
            errorText.text = wrongCodeText;
            return;
        }

        if (uploader != null) uploader.SendNow();
        Close();
    }

    private void Decline()
    {
        TelemetryPlayer.Decline();
        Close();
    }

    private static void OpenFolder()
    {
        System.IO.Directory.CreateDirectory(SessionStore.Folder);
        Application.OpenURL("file:///" + SessionStore.Folder);
    }
}
