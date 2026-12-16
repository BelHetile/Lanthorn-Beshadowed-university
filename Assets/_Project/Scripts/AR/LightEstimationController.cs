using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;

namespace ARTD.AR
{
    [RequireComponent(typeof(Light))]
    public class LightEstimationController : MonoBehaviour
    {
        [SerializeField] ARCameraManager m_CameraManager;
        [SerializeField] float m_IntensityMultiplier = 1.2f;

        Light m_Light;
        float m_BaseIntensity;
        Color m_BaseColor;
        Quaternion m_BaseRotation;

        public float? brightness { get; private set; }

        void Awake()
        {
            m_Light = GetComponent<Light>();
            m_BaseIntensity = m_Light.intensity;
            m_BaseColor = m_Light.color;
            m_BaseRotation = transform.rotation;
        }

        void OnEnable()
        {
            if (m_CameraManager == null)
                return;

            m_CameraManager.requestedLightEstimation =
                LightEstimation.AmbientIntensity |
                LightEstimation.AmbientColor |
                LightEstimation.AmbientSphericalHarmonics |
                LightEstimation.MainLightDirection |
                LightEstimation.MainLightIntensity;
            m_CameraManager.frameReceived += OnFrame;
        }

        void OnDisable()
        {
            if (m_CameraManager != null)
                m_CameraManager.frameReceived -= OnFrame;
        }

        void OnFrame(ARCameraFrameEventArgs args)
        {
            var est = args.lightEstimation;

            brightness = est.averageMainLightBrightness ?? est.averageBrightness;
            m_Light.intensity = brightness.HasValue ? brightness.Value * m_IntensityMultiplier : m_BaseIntensity;

            var color = est.mainLightColor ?? est.colorCorrection;
            m_Light.color = color ?? m_BaseColor;

            var direction = est.mainLightDirection;
            transform.rotation = direction.HasValue
                ? Quaternion.LookRotation(direction.Value)
                : m_BaseRotation;

            if (est.ambientSphericalHarmonics.HasValue)
            {
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.ambientProbe = est.ambientSphericalHarmonics.Value;
            }
        }
    }
}
