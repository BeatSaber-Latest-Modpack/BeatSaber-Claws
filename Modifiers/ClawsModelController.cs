using System;
using SiraUtil.Interfaces;
using UnityEngine;
using Zenject;
using Logger = IPA.Logging.Logger;

namespace Claws.Modifiers
{
    internal class ClawsModelController : SaberModelController, IColorable, IPreSaberModelInit
    {
        const float ClawsModelScale = 0.3f;

        #region Saber Asset Management
        internal static GameObject LeftSaber;
        internal static GameObject RightSaber;

        internal static void LoadSaberAsset()
        {
            // The bundle's root object carries a SaberDescriptor from CustomSaber.dll (shipped in Libs by the custom saber
            // mods). That library is only loaded when something first uses it, usually after Claws initializes, so Unity
            // logs "referenced script (SaberDescriptor) is missing". Load it first when it's installed; Claws itself
            // never uses the descriptor, so a missing library is fine.
            try
            {
                Type.GetType("SaberDescriptor, CustomSaber", false);
            }
            catch (Exception)
            {
                // Library not installed, or failed to load: only the warning remains
            }

            GameObject sabers;

            using (var stream = Plugin.Assembly.GetManifestResourceStream(Plugin.ClawsSaberResourceName))
            {
                sabers = AssetBundle.LoadFromStream(stream).LoadAsset<GameObject>("_CustomSaber");
            }

            foreach (Transform t in sabers.transform)
            {
                if (t.name == "LeftSaber")
                    LeftSaber = t.gameObject;
                else if (t.name == "RightSaber")
                    RightSaber = t.gameObject;

                if (LeftSaber != null && RightSaber != null)
                    break;
            }
        }
        #endregion

        Color _color;
        public Color Color
        {
            get => _color;
            set => SetColor(value);
        }

        Saber _saber;
        GameObject _saberContainer;
        ClawTrail _trail;

        [InjectOptional] readonly SaberModelContainer.InitData _initData = new SaberModelContainer.InitData();
        [Inject] readonly ColorManager _colorManager;

        MaterialPropertyBlock _materialPropertyBlock;

        public bool PreInit(Transform parent, Saber saber)
        {
            _saber = saber;

            _saberContainer = Instantiate(
                _saber.saberType == SaberType.SaberA
                    ? LeftSaber
                    : RightSaber,
                parent, false);
            gameObject.transform.SetParent(parent);

            _saberContainer.transform.localScale = new Vector3(1, 1, Preferences.Length / ClawsModelScale);

            var saberTrail = this.GetPrivateField<SaberTrail>(typeof(SaberModelController), "_saberTrail");

            _trail = _saberContainer.AddComponent<ClawTrail>();
            _trail.RegisterPrefab(
                saberTrail.GetPrivateField<SaberTrailRenderer>("_trailRendererPrefab"),
                saberTrail.GetPrivateField<DiContainer>("_container"),
                saberTrail.GetPrivateField<TimeHelper>("_timeHelper"));

            Color = _colorManager.ColorForSaberType(_saber.saberType);

            ApplyHitboxMod();

            var saberHand = _saber.saberType == SaberType.SaberA ? "Left" : "Right";
            Plugin.Log.Log(Logger.Level.Debug, $"{saberHand} claw initialized.");

            return false;
        }

        void SetColor(Color color)
        {
            _color = color;

            _trail.Setup((_color * _initData.trailTintColor).linear, _saber.movementDataForVisualEffects);

            if (_materialPropertyBlock == null)
                _materialPropertyBlock = new MaterialPropertyBlock();

            _materialPropertyBlock.SetColor("_Color", color);

            foreach (var renderer in _saberContainer.GetComponentsInChildren<Renderer>())
                renderer.SetPropertyBlock(_materialPropertyBlock);
        }

        void ApplyHitboxMod()
        {
            var saberTop = _saber.GetPrivateField<Transform>("_saberBladeTopTransform");
            var saberBottom = _saber.GetPrivateField<Transform>("_saberBladeBottomTransform");

            saberTop.localPosition = new Vector3(saberTop.localPosition.x, saberTop.localPosition.y, saberBottom.localPosition.z + Preferences.Length);
        }
    }
}
