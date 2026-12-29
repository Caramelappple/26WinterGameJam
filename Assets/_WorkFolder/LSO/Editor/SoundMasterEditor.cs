using System;
using System.Collections.Generic;
using DevLib.ServiceLocator;
using DevLib.SoundSystem.Runtime;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SoundMaster))]
public sealed class SoundMasterEditor : Editor
{
    private const string MasterGuid = "774207895fab05abe83842b79936d1d7";
    private enum Section { Music, Ambience, Interface, Building, Combat, Result, Other }
    private static readonly string[] Titles = { "배경 음악", "환경음", "메뉴", "건설과 경제", "전투", "결과", "기타" };
    private readonly HashSet<Section> _closed = new();
    private string _search = "";
    private AudioSource _preview;
    private SoundClipSO _playing;
    private SoundMaster Master => (SoundMaster)target;

    [MenuItem("Tools/Audio/Sound Master")]
    private static void Open()
    {
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<SoundMaster>(AssetDatabase.GUIDToAssetPath(MasterGuid));
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    private void OnEnable()
    {
        Undo.undoRedoPerformed += RefreshVolumes;
        EditorApplication.playModeStateChanged += HandleModeChange;
    }

    private void OnDisable()
    {
        Undo.undoRedoPerformed -= RefreshVolumes;
        EditorApplication.playModeStateChanged -= HandleModeChange;
        StopPreview();
    }

    private void HandleModeChange(PlayModeStateChange state) => StopPreview();

    public override void OnInspectorGUI()
    {
        EditorGUILayout.LabelField("기본 음량 (%)", EditorStyles.boldLabel);
        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
        {
            Level("전체", ref Master.master);
            Level("배경 음악", ref Master.music);
            Level("환경음", ref Master.ambience);
            Level("효과음", ref Master.effects);
        }

        EditorGUILayout.HelpBox("플레이 중에도 에셋에 반영됩니다. 게임 설정의 볼륨은 따로 적용됩니다.", MessageType.None);
        using (new EditorGUILayout.HorizontalScope())
        {
            _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField);
            using (new EditorGUI.DisabledScope(!_preview))
                if (GUILayout.Button("듣기 중지", GUILayout.Width(70))) StopPreview();
            if (GUILayout.Button("저장", GUILayout.Width(45))) SaveMix();
        }

        var rows = CollectRows();
        if (rows.Count == 0) EditorGUILayout.LabelField("일치하는 소리가 없습니다.");
        for (int i = 0; i < Titles.Length; i++)
        {
            Section section = (Section)i;
            if (!rows.TryGetValue(section, out var clips)) continue;
            bool show = EditorGUILayout.BeginFoldoutHeaderGroup(!_closed.Contains(section), $"{Titles[i]}  ·  {clips.Count}");
            if (show)
            {
                _closed.Remove(section);
                foreach (var row in clips) DrawClip(row.title, row.clip);
            }
            else _closed.Add(section);
            EditorGUILayout.EndFoldoutHeaderGroup();
        }
    }

    private void Level(string title, ref float value)
    {
        using var row = new EditorGUILayout.HorizontalScope();
        GUILayout.Label(title, GUILayout.Width(76));
        EditorGUI.BeginChangeCheck();
        float next = Slider(value);
        if (!EditorGUI.EndChangeCheck()) return;
        Undo.RecordObject(Master, "사운드 그룹 음량");
        value = next;
        EditorUtility.SetDirty(Master);
        RefreshVolumes();
    }

    private static float Slider(float volume) =>
        EditorGUILayout.Slider(volume * 100f, 0f, 100f, GUILayout.MinWidth(75)) / 100f;

    private void DrawClip(string title, SoundClipSO clip)
    {
        using var row = new EditorGUILayout.HorizontalScope();
        if (!clip || !clip.clip)
        {
            EditorGUILayout.LabelField(title, "클립 누락");
            return;
        }

        if (GUILayout.Button(_playing == clip ? "정지" : "듣기", EditorStyles.miniButton, GUILayout.Width(38)))
        {
            if (_playing == clip) StopPreview();
            else Preview(clip);
        }
        GUILayout.Label(new GUIContent(title, clip.name + "  /  " + clip.clip.name), GUILayout.Width(98));
        EditorGUI.BeginChangeCheck();
        float level = Slider(clip.volume);
        bool muted = GUILayout.Toggle(clip.muted, "음소거", EditorStyles.miniButton, GUILayout.Width(51));
        if (!EditorGUI.EndChangeCheck()) return;
        Undo.RecordObject(clip, "개별 사운드 음량");
        clip.volume = level;
        clip.muted = muted;
        EditorUtility.SetDirty(clip);
        RefreshVolumes();
    }

    private Dictionary<Section, List<(string title, SoundClipSO clip)>> CollectRows()
    {
        var rows = new Dictionary<Section, List<(string, SoundClipSO)>>();
        void Add(Section group, string name, SoundClipSO clip)
        {
            if (_search.Length > 0 && name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0 &&
                (!clip || clip.name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) < 0)) return;
            if (!rows.TryGetValue(group, out var list)) rows[group] = list = new();
            list.Add((name, clip));
        }

        Add(Section.Music, "평상시", Master.exploration);
        Add(Section.Music, "전투 음악", Master.battle);
        if (!Master.library)
        {
            EditorGUILayout.HelpBox("SFX 라이브러리가 연결되지 않았습니다.", MessageType.Error);
            return rows;
        }
        foreach (var entry in Master.library.Entries)
        {
            var (section, label) = Describe(entry.sound);
            for (int i = 0; i < entry.clips.Length; i++)
                Add(section, entry.clips.Length > 1 ? $"{label} {(char)('A' + i)}" : label, entry.clips[i]);
        }
        return rows;
    }

    private static (Section, string) Describe(SfxId id) => id switch
    {
        SfxId.Ocean => (Section.Ambience, "파도"),
        SfxId.Grass => (Section.Ambience, "풀 스치는 소리"),
        SfxId.Wind => (Section.Ambience, "습격 바람"),
        SfxId.Seagull => (Section.Ambience, "아침 갈매기"),
        SfxId.Crow => (Section.Ambience, "노을 까마귀"),
        SfxId.Owl => (Section.Ambience, "밤 부엉이"),
        SfxId.MenuHover => (Section.Interface, "버튼 호버"),
        SfxId.MenuClick => (Section.Interface, "버튼 클릭"),
        SfxId.Select => (Section.Building, "건물 선택"),
        SfxId.RotateLeft => (Section.Building, "왼쪽 회전"),
        SfxId.RotateRight => (Section.Building, "오른쪽 회전"),
        SfxId.Build => (Section.Building, "건설"),
        SfxId.Invalid => (Section.Building, "건설 불가"),
        SfxId.Synergy => (Section.Building, "시너지"),
        SfxId.Repair => (Section.Building, "등대 수리"),
        SfxId.Coin => (Section.Building, "철거 환불"),
        SfxId.Income => (Section.Building, "스테이지 수입"),
        SfxId.Arrow => (Section.Combat, "화살 발사"),
        SfxId.Cannon => (Section.Combat, "대포 발사"),
        SfxId.Catapult => (Section.Combat, "투석기 발사"),
        SfxId.EnemyHit => (Section.Combat, "적 피격"),
        SfxId.Sink => (Section.Combat, "침몰"),
        SfxId.LighthouseHit => (Section.Combat, "등대 피격"),
        SfxId.Victory => (Section.Result, "방어 성공"),
        SfxId.Defeat => (Section.Result, "패배"),
        _ => (Section.Other, id.ToString())
    };

    private void SaveMix()
    {
        AssetDatabase.SaveAssetIfDirty(Master);
        if (Master.exploration) AssetDatabase.SaveAssetIfDirty(Master.exploration);
        if (Master.battle) AssetDatabase.SaveAssetIfDirty(Master.battle);
        if (!Master.library) return;
        foreach (var entry in Master.library.Entries)
            foreach (var clip in entry.clips)
                if (clip) AssetDatabase.SaveAssetIfDirty(clip);
    }

    private void RefreshVolumes()
    {
        if (_preview && _playing) _preview.volume = Master.Volume(_playing);
        if (Application.isPlaying && AudioService.Active)
        {
            foreach (var player in AudioService.Active.GetComponentsInChildren<SoundPlayer>())
                if (player.CurrentClip) player.ApplyGain(Master.Gain(player.CurrentClip));
        }
        Repaint();
    }

    private void Preview(SoundClipSO data)
    {
        StopPreview();
        var go = EditorUtility.CreateGameObjectWithHideFlags("~SoundMasterPreview", HideFlags.HideAndDontSave, typeof(AudioSource));
        _preview = go.GetComponent<AudioSource>();
        _playing = data;
        _preview.playOnAwake = false;
        _preview.clip = data.clip;
        _preview.volume = Master.Volume(data);
        _preview.pitch = data.pitch;
        _preview.loop = data.isLoop;
        _preview.timeSamples = Mathf.RoundToInt(data.startTime * data.clip.frequency);
        _preview.Play();
        EditorApplication.update += CheckPreview;
    }

    private void CheckPreview()
    {
        if (!_preview || !_playing || !_preview.isPlaying ||
            (_playing.endTime > _playing.startTime && _preview.time >= _playing.endTime))
        {
            StopPreview();
            Repaint();
        }
    }

    private void StopPreview()
    {
        EditorApplication.update -= CheckPreview;
        if (_preview) DestroyImmediate(_preview.gameObject);
        _preview = null;
        _playing = null;
    }
}
