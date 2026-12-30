using UnityEngine;
using System.Collections;

public class Parryable : MonoBehaviour
{
    public bool isParryable = false;    // set to true during the parry window
    public System.Action onParried;     // parry event

    private const float HITSTOP_TIME = 0.35f;

    public void Parry()
    {
        if (isParryable)
            onParried?.Invoke();
            ScreenFlash.Instance.Flash(new Color(1f, 1f, 1f, 0.1f), HITSTOP_TIME, false);
            StartCoroutine(ParryHitstop());
    }

    IEnumerator ParryHitstop()
    {
        // CameraFollow.Instance.Shake(2f, 0.2f);
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(HITSTOP_TIME);
        Time.timeScale = 1f;
        CameraFollow.Instance.Shake(2f, 0.2f);
    }

}
