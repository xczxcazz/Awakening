using System;
using UnityEngine;

namespace Awakening.Gameplay.HorizonSanctuary
{
    /// <summary>
    /// A warm, slow fade to soft light and back, across a scene load. Never black, never a flash.
    /// Lives across scenes for the length of one trip.
    /// </summary>
    public sealed class SanctuaryFader : MonoBehaviour
    {
        static SanctuaryFader s_instance;
        public static bool Busy => s_instance != null;

        float _seconds, _t;
        bool _loaded;
        string _line;
        Action _load;
        Texture2D _tex;
        GUIStyle _style;

        public static void Run(float seconds, string line, Action load)
        {
            if (s_instance != null) return;
            var go = new GameObject("SanctuaryFader");
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<SanctuaryFader>();
            s_instance._seconds = Mathf.Max(0.2f, seconds);
            s_instance._line = line;
            s_instance._load = load;
        }

        void Awake()
        {
            _tex = new Texture2D(1, 1);
            _tex.SetPixel(0, 0, Color.white);
            _tex.Apply();
        }

        void Update()
        {
            _t += Time.unscaledDeltaTime;
            if (!_loaded && _t >= _seconds)
            {
                _loaded = true;
                _load?.Invoke();
            }
            if (_t >= _seconds * 2f + 0.5f) Destroy(gameObject);
        }

        /// <summary>0..1 cover: rises over the first half, holds briefly across the load, falls over the second.</summary>
        float Cover => _t < _seconds ? Mathf.SmoothStep(0f, 1f, _t / _seconds) : Mathf.SmoothStep(1f, 0f, (_t - _seconds - 0.5f) / _seconds);

        void OnGUI()
        {
            GUI.depth = -1000;
            var prev = GUI.color;
            GUI.color = new Color(1f, 0.93f, 0.82f, Cover);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _tex);
            if (!string.IsNullOrEmpty(_line))
            {
                _style ??= new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
                GUI.color = new Color(0.35f, 0.25f, 0.2f, Cover);
                GUI.Label(new Rect(Screen.width * 0.2f, Screen.height * 0.4f, Screen.width * 0.6f, 80f), _line, _style);
            }
            GUI.color = prev;
        }

        void OnDestroy()
        {
            if (_tex != null) Destroy(_tex);
            if (s_instance == this) s_instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => s_instance = null;
    }
}
