using UnityEngine;

// 플레이어가 설정 창에서 정한 소리 크기 (0~1). 껐다 켜도 기억함.
// 소리를 내는 스크립트는 자기 음량에 이 값을 곱해서 쓴다.
public static class SoundSettings
{
    private const string SfxKey = "SfxVolume";
    private const string BgmKey = "BgmVolume";

    public static float Sfx
    {
        get { return PlayerPrefs.GetFloat(SfxKey, 1f); }
        set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); }
    }

    public static float Bgm
    {
        get { return PlayerPrefs.GetFloat(BgmKey, 1f); }
        set { PlayerPrefs.SetFloat(BgmKey, Mathf.Clamp01(value)); }
    }
}
