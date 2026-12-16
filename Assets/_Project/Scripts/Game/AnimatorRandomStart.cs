using UnityEngine;

namespace ARTD.Game
{
    [RequireComponent(typeof(Animator))]
    public class AnimatorRandomStart : MonoBehaviour
    {
        void Start()
        {
            var animator = GetComponent<Animator>();
            animator.Play(animator.GetCurrentAnimatorStateInfo(0).fullPathHash, 0, Random.value);
        }
    }
}
