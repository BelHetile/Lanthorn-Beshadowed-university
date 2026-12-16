using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace ARTD.AR
{
    [RequireComponent(typeof(ARSession))]
    public class ARSessionBootstrap : MonoBehaviour
    {
        static bool s_StartedBefore;

        void Start()
        {
            if (s_StartedBefore)
                GetComponent<ARSession>().Reset();
            s_StartedBefore = true;
        }
    }
}
