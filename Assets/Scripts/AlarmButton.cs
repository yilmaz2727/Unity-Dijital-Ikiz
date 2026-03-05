using UnityEngine;
using TMPro;

public class AlarmController : MonoBehaviour
{
    [Header("Siren")]
    public AudioSource siren;

    [Header("UI")]
    public TMP_Text alarmButtonText;

    public bool AlarmStarted { get; private set; }
    public bool AllFiresExtinguished { get; private set; }

    int totalFires;
    int extinguishedFires;

    void OnEnable()
    {
        FireHealth.OnAnyFireExtinguished += OnFireOut;
    }

    void OnDisable()
    {
        FireHealth.OnAnyFireExtinguished -= OnFireOut;
    }

    void Start()
    {
        totalFires = FindObjectsOfType<FireHealth>(true).Length;
        UpdateButtonText();
    }

    public void OnAlarmButtonPressed()
    {
        if (!AlarmStarted)
        {
            StartAlarm();
            return;
        }

        if (AllFiresExtinguished)
        {
            StopAlarm();
        }
        else
        {
            Debug.Log("Yangýn bitmeden alarm kapatýlamaz");
        }
    }

    void StartAlarm()
    {
        AlarmStarted = true;

        if (siren != null)
        {
            siren.loop = true;
            siren.Play();
        }

        UpdateButtonText();
    }

    void StopAlarm()
    {
        AlarmStarted = false;

        if (siren != null)
            siren.Stop();

        UpdateButtonText();
    }

    void OnFireOut()
    {
        extinguishedFires++;

        if (extinguishedFires >= totalFires)
        {
            AllFiresExtinguished = true;
            Debug.Log("Tüm yangýnlar söndü, alarmý kapatabilirsiniz.");
        }
    }

    void UpdateButtonText()
    {
        if (alarmButtonText == null) return;

        if (!AlarmStarted)
            alarmButtonText.text = "ALARM AÇ";
        else
            alarmButtonText.text = "ALARM KAPAT";
    }
}