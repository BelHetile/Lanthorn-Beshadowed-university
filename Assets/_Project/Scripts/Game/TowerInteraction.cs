using System;
using ARTD.AR;
using ARTD.Core;
using UnityEngine;

namespace ARTD.Game
{
    public class TowerInteraction : MonoBehaviour
    {
        [SerializeField] Camera m_Camera;
        [SerializeField] BoardPlacementController m_Placement;

        static readonly RaycastHit[] s_Hits = new RaycastHit[16];

        BuildPad m_SelectedPad;
        Tower m_SelectedTower;

        public BuildPad selectedPad => m_SelectedPad;
        public Tower selectedTower => m_SelectedTower;

        public event Action SelectionChanged;

        void Update()
        {
            var game = GameManager.Instance;
            bool canInteract = game != null && game.isPlaying && !game.paused &&
                               m_Placement != null && m_Placement.state == PlacementState.Locked;

            if (!canInteract)
            {
                if (m_SelectedPad != null || m_SelectedTower != null)
                    ClearSelection();
                return;
            }

            if (m_SelectedTower == null && m_SelectedPad != null && !m_SelectedPad.isFree)
                Select(m_SelectedPad.tower, null);

            if (!InputUtil.TryGetTap(out var screenPos))
                return;

            var ray = m_Camera.ScreenPointToRay(screenPos);
            int count = Physics.RaycastNonAlloc(ray, s_Hits, 20f, ~0, QueryTriggerInteraction.Collide);
            Array.Sort(s_Hits, 0, count, HitComparer.Instance);

            for (int i = 0; i < count; i++)
            {
                var col = s_Hits[i].collider;
                var tower = col.GetComponentInParent<Tower>();
                if (tower != null)
                {
                    Select(tower, null);
                    return;
                }
                var pad = col.GetComponentInParent<BuildPad>();
                if (pad != null)
                {
                    if (pad.isFree) Select(null, pad);
                    else Select(pad.tower, null);
                    return;
                }
            }

            ClearSelection();
        }

        public void ClearSelection() => Select(null, null);

        void Select(Tower tower, BuildPad pad)
        {
            if (m_SelectedTower == tower && m_SelectedPad == pad)
                return;

            if (m_SelectedTower != null) m_SelectedTower.ShowRange(false);
            if (m_SelectedPad != null) m_SelectedPad.SetHighlighted(false);

            m_SelectedTower = tower;
            m_SelectedPad = pad;

            if (m_SelectedTower != null) m_SelectedTower.ShowRange(true);
            if (m_SelectedPad != null) m_SelectedPad.SetHighlighted(true);

            if (tower != null || pad != null)
                AudioManager.Click();
            SelectionChanged?.Invoke();
        }

        public void BuildSelected(TowerDefinition def)
        {
            var game = GameManager.Instance;
            if (game == null || m_SelectedPad == null)
                return;
            var tower = game.Build(m_SelectedPad, def);
            if (tower != null)
                Select(tower, null);
        }

        public void UpgradeSelected()
        {
            var game = GameManager.Instance;
            if (game != null && m_SelectedTower != null && game.Upgrade(m_SelectedTower))
            {
                m_SelectedTower.ShowRange(true);
                SelectionChanged?.Invoke();
            }
        }

        public void SellSelected()
        {
            var game = GameManager.Instance;
            if (game == null || m_SelectedTower == null)
                return;
            game.Sell(m_SelectedTower);
            m_SelectedTower = null;
            ClearSelection();
            SelectionChanged?.Invoke();
        }

        sealed class HitComparer : System.Collections.Generic.IComparer<RaycastHit>
        {
            public static readonly HitComparer Instance = new();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
