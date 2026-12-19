using UnityEngine;
using Ami.BroAudio;

public class backgroundMusicPlayer : MonoBehaviour
{
    [SerializeField] private SoundID BGM;

    private void Start()
    {
        if (!Ami.BroAudio.Runtime.SoundManager.HasInstance)
            Ami.BroAudio.Runtime.SoundManager.Init();
        BroAudio.Play(BGM);
    }



}
