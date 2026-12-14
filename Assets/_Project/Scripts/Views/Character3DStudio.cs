using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.UI;

namespace IdleCityTycoon.Views
{
    public enum CharacterRole { Staff = 0, Guest = 1, Vip = 2, Resident = 3 }

    public class Character3DStudio
    {
        private class StudioSlot
        {
            public GameObject Root, Model;
            public Camera Cam;
            public RenderTexture Rt;
            public Vector3 BaseLocalPos;
            public float Height, Phase;
            public PlayableGraph Graph;
            public AnimationClipPlayable ClipPlayable;
            public AnimationClip Clip;
            public bool HasRealAnim;
        }

        private class BoundAgent
        {
            public RectTransform Rt;
            public RawImage Raw;
            public float LastX;
        }

        private readonly Dictionary<CharacterRole, StudioSlot> _slots = new Dictionary<CharacterRole, StudioSlot>();
        private readonly List<BoundAgent> _movingAgents = new List<BoundAgent>();
        private readonly AnimationClip _walkClip, _idleClip;
        private readonly bool _forceUnlitFor2D;

        private GameObject _studioRoot;
        private Transform _agentLayer, _vipLayer, _houseResident, _vipAvatar;
        private float _animTime, _scanTimer;

        public Character3DStudio(GameObject staff, GameObject guest, GameObject vip, GameObject resident,
            AnimationClip walkClip = null, AnimationClip idleClip = null, bool forceUnlitFor2D = true)
        {
            _walkClip = walkClip;
            _idleClip = idleClip;
            _forceUnlitFor2D = forceUnlitFor2D;
            _studioRoot = new GameObject("Character3DStudioRoot");

            var lightObj = new GameObject("StudioDirectionalLight", typeof(Light));
            lightObj.transform.SetParent(_studioRoot.transform, false);
            lightObj.transform.rotation = Quaternion.Euler(35f, 155f, 0f);
            var l = lightObj.GetComponent<Light>();
            l.type = LightType.Directional;
            l.intensity = 1.25f;

            CreateSlot(CharacterRole.Staff, staff, 0);
            CreateSlot(CharacterRole.Guest, guest, 1);
            CreateSlot(CharacterRole.Vip, vip, 2);
            CreateSlot(CharacterRole.Resident, resident, 3);
        }

        public bool HasAnyCharacter() => _slots.Count > 0;

        public Texture GetTexture(CharacterRole role)
        {
            if (_slots.TryGetValue(role, out var slot)) return slot.Rt;
            foreach (var kv in _slots) return kv.Value.Rt;
            return null;
        }

        private void CreateSlot(CharacterRole role, GameObject prefab, int index)
        {
            if (prefab == null) return;

            var slotRoot = new GameObject("Slot_" + role);
            slotRoot.transform.SetParent(_studioRoot.transform, false);
            slotRoot.transform.position = new Vector3(2000f + index * 40f, 0f, 0f);

            var model = UnityEngine.Object.Instantiate(prefab, slotRoot.transform);
            model.transform.localPosition = Vector3.zero;
            float baseYaw = (role == CharacterRole.Vip) ? 12f : -45f;
            model.transform.localRotation = Quaternion.Euler(0f, baseYaw, 0f);

            foreach (var al in model.GetComponentsInChildren<AudioListener>(true))
                UnityEngine.Object.Destroy(al);

            var renderers = model.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new Bounds(slotRoot.transform.position + Vector3.up, Vector3.one);
            bool hasBounds = false;

            foreach (var r in renderers)
            {
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                if (_forceUnlitFor2D) Apply2DFriendlyMaterials(r);
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }

            float height = Mathf.Max(bounds.size.y, 0.5f);
            float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z, 0.5f);

            var rt = new RenderTexture(256, 256, 16, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 2;
            rt.Create();

            var camObj = new GameObject("Cam_" + role, typeof(Camera));
            camObj.transform.SetParent(slotRoot.transform, false);
            camObj.transform.position = bounds.center + new Vector3(0f, height * 0.08f, maxDim * 2.25f);
            camObj.transform.LookAt(bounds.center + new Vector3(0f, height * 0.02f, 0f));

            var cam = camObj.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = 32f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 25f;
            cam.depth = -20;
            cam.targetTexture = rt;

            var slot = new StudioSlot
            {
                Root = slotRoot, Model = model, Cam = cam, Rt = rt,
                BaseLocalPos = model.transform.localPosition, Height = height, Phase = index * 1.4f
            };

            AnimationClip chosenClip = (role == CharacterRole.Vip) ? (_idleClip != null ? _idleClip : _walkClip) : (_walkClip != null ? _walkClip : _idleClip);
            SetupPlayableAnimation(slot, chosenClip, role);
            _slots[role] = slot;
        }

        private void SetupPlayableAnimation(StudioSlot slot, AnimationClip clip, CharacterRole role)
        {
            if (clip == null) return;
            var anim = slot.Model.GetComponentInChildren<Animator>(true);
            if (anim == null) anim = slot.Model.AddComponent<Animator>();

            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var graph = PlayableGraph.Create("CharAnim_" + role);
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(graph, "AnimOut", anim);
            var clipPlayable = AnimationClipPlayable.Create(graph, clip);
            clipPlayable.SetSpeed(role == CharacterRole.Vip ? 1.0 : 1.15);
            output.SetSourcePlayable(clipPlayable);
            graph.Play();

            slot.Graph = graph;
            slot.ClipPlayable = clipPlayable;
            slot.Clip = clip;
            slot.HasRealAnim = true;
        }

        private void Apply2DFriendlyMaterials(Renderer r)
        {
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Unlit/Texture");
            if (unlit == null) return;

            var mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                var oldMat = mats[i];
                if (oldMat == null) continue;
                Texture tex = oldMat.HasProperty("_BaseMap") ? oldMat.GetTexture("_BaseMap") : (oldMat.HasProperty("_MainTex") ? oldMat.GetTexture("_MainTex") : null);
                Color col = oldMat.HasProperty("_BaseColor") ? oldMat.GetColor("_BaseColor") : (oldMat.HasProperty("_Color") ? oldMat.GetColor("_Color") : Color.white);

                var newMat = new Material(unlit);
                if (newMat.HasProperty("_BaseMap") && tex != null) newMat.SetTexture("_BaseMap", tex);
                else if (newMat.HasProperty("_MainTex") && tex != null) newMat.SetTexture("_MainTex", tex);
                if (newMat.HasProperty("_BaseColor")) newMat.SetColor("_BaseColor", col);
                else if (newMat.HasProperty("_Color")) newMat.SetColor("_Color", col);
                mats[i] = newMat;
            }
            r.materials = mats;
        }

        public void AttachToCanvas(Canvas canvas)
        {
            if (canvas == null || !HasAnyCharacter()) return;
            var root = canvas.transform;
            _agentLayer = root.Find("DraggableMapViewport/MapWorldContent/AgentLayer");
            _vipLayer = root.Find("DraggableMapViewport/MapWorldContent/VipLayer");
            _houseResident = root.Find("MyHouseInteriorView/RoomCutaway/Resident");
            _vipAvatar = root.Find("CelebrityPopup/VipCard/BodyRow/VipAvatar");
            BindAllTargets();
        }

        public void Tick(float dt)
        {
            if (!HasAnyCharacter()) return;

            _animTime += dt;
            foreach (var kv in _slots)
            {
                var s = kv.Value;
                if (s.Model == null) continue;

                if (s.HasRealAnim)
                {
                    if (s.Clip != null && s.Clip.length > 0.05f && s.ClipPlayable.GetTime() >= s.Clip.length)
                        s.ClipPlayable.SetTime(0.0);
                    s.Model.transform.localPosition = s.BaseLocalPos;
                }
                else
                {
                    float t = _animTime * 6.5f + s.Phase;
                    float bob = Mathf.Abs(Mathf.Sin(t)) * (s.Height * 0.045f);
                    s.Model.transform.localPosition = s.BaseLocalPos + new Vector3(0f, bob, 0f);
                    float yaw = (kv.Key == CharacterRole.Vip ? 12f : -45f) + Mathf.Sin(_animTime * 1.4f + s.Phase) * 12f;
                    s.Model.transform.localRotation = Quaternion.Euler(0f, yaw, Mathf.Sin(t) * 3.5f);
                }
            }

            _scanTimer += dt;
            if (_scanTimer >= 0.25f) { _scanTimer = 0f; BindAllTargets(); }

            for (int i = _movingAgents.Count - 1; i >= 0; i--)
            {
                var a = _movingAgents[i];
                if (a.Rt == null || a.Raw == null) { _movingAgents.RemoveAt(i); continue; }
                float dx = a.Rt.anchoredPosition.x - a.LastX;
                if (dx > 0.2f) a.Raw.uvRect = new Rect(0f, 0f, 1f, 1f);
                else if (dx < -0.2f) a.Raw.uvRect = new Rect(1f, 0f, -1f, 1f);
                a.LastX = a.Rt.anchoredPosition.x;
            }
        }

        private void BindAllTargets()
        {
            if (_agentLayer != null)
            {
                for (int i = 0; i < _agentLayer.childCount; i++)
                {
                    var child = _agentLayer.GetChild(i);
                    if (child.Find("Char3D_Raw") != null) continue;
                    var role = child.name == "NV" ? CharacterRole.Staff : CharacterRole.Guest;
                    var raw = AttachRawImage(child, role, new Vector2(128f, 128f), true, true);
                    if (raw != null) _movingAgents.Add(new BoundAgent { Rt = child.GetComponent<RectTransform>(), Raw = raw, LastX = child.GetComponent<RectTransform>().anchoredPosition.x });
                }
            }

            if (_vipLayer != null)
            {
                var vipNpc = _vipLayer.Find("CelebrityOnMap");
                if (vipNpc != null && vipNpc.Find("Char3D_Raw") == null)
                {
                    var bg = vipNpc.GetComponent<Image>(); if (bg != null) bg.color = new Color(1f, 1f, 1f, 0f);
                    for (int i = 0; i < vipNpc.childCount; i++)
                    {
                        var c = vipNpc.GetChild(i);
                        if (c.name.Contains("NGƯỜI")) c.gameObject.SetActive(false);
                    }
                    AttachRawImage(vipNpc, CharacterRole.Vip, new Vector2(185f, 185f), false, false);
                }
            }

            if (_houseResident != null && _houseResident.Find("Char3D_Raw") == null)
            {
                var raw = AttachRawImage(_houseResident, CharacterRole.Resident, new Vector2(190f, 190f), true, true);
                if (raw != null) _movingAgents.Add(new BoundAgent { Rt = _houseResident.GetComponent<RectTransform>(), Raw = raw, LastX = _houseResident.GetComponent<RectTransform>().anchoredPosition.x });
            }

            if (_vipAvatar != null && _vipAvatar.Find("Char3D_Raw") == null)
                AttachRawImage(_vipAvatar, CharacterRole.Vip, new Vector2(160f, 160f), false, true);
        }

        private RawImage AttachRawImage(Transform target, CharacterRole role, Vector2 size, bool hideParentBg, bool hideChildTexts)
        {
            var tex = GetTexture(role);
            if (tex == null) return null;

            if (hideParentBg)
            {
                var img = target.GetComponent<Image>(); if (img != null) img.color = new Color(1f, 1f, 1f, 0f);
                var sh = target.GetComponent<Shadow>(); if (sh != null) sh.enabled = false;
            }
            if (hideChildTexts)
            {
                foreach (var t in target.GetComponentsInChildren<Text>(true)) t.gameObject.SetActive(false);
            }

            var go = new GameObject("Char3D_Raw", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(target, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 16f); rt.sizeDelta = size;
            var raw = go.GetComponent<RawImage>(); raw.texture = tex; raw.raycastTarget = false;
            return raw;
        }

        public void Dispose()
        {
            foreach (var kv in _slots)
            {
                if (kv.Value.Graph.IsValid()) kv.Value.Graph.Destroy();
                if (kv.Value.Rt != null) kv.Value.Rt.Release();
            }
            _slots.Clear();
            if (_studioRoot != null) UnityEngine.Object.Destroy(_studioRoot);
        }
    }
}
