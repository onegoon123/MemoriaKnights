using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Managers.UI // 네임스페이스 추가로 충돌 방지
{
    public class AttendanceUI : MonoBehaviour
    {
        public GameObject panel;        // 메인 UI 패널
        public Transform gridRoot;      // 슬롯들이 생성될 부모 Transform (Grid Layout)
        public Button button;           // 버튼

        private Managers.AttendanceManager _manager;
        private List<AttendanceSlot> _slots = new List<AttendanceSlot>();
        private System.Action _onCloseCallback;


        private void Start()
        {
            if (button != null) button.onClick.AddListener(OnButtonClick);
        }

        public void Initialize(Managers.AttendanceManager manager, System.Action onClose = null)
        {
            _manager = manager;
            _onCloseCallback = onClose;
            RefreshUI();
        }

        public void Open()
        {
            panel.SetActive(true);
            if (_manager == null)
            {
                _manager = FindFirstObjectByType<Managers.AttendanceManager>();
                RefreshUI();
            }
        }



        public void RefreshUI()
        {
            if (_manager == null) return;
            if (BackendGameData.userData == null) return;

            _slots.Clear();

            List<Managers.AttendanceReward> rewards = _manager.monthlyRewards;
            int claimedCount = BackendGameData.userData.attendanceCount;

            // 이미 받은 횟수 = claimedCount
            // 다음 받을 인덱스 = claimedCount (0-based index)
            int nextRewardIndex = claimedCount;

            bool canClaimToday = _manager.hasPendingReward;

            for (int i = 0; i < rewards.Count; i++)
            {
                AttendanceSlot slot = gridRoot.GetChild(i).GetComponent<AttendanceSlot>(); ;

                bool isClaimed = (i < claimedCount);
                
                // 오늘 받을 차례인가?
                // 수령 가능 상태이고, 이번 인덱스가 다음 보상 인덱스라면 강조
                bool isTodayCurrent = (canClaimToday && i == nextRewardIndex);

                slot.Setup(i, rewards[i], isClaimed, isTodayCurrent);
                _slots.Add(slot);
            }
        }

        public void OnButtonClick()
        {
            if (_manager != null && _manager.hasPendingReward)
            {
                _manager.ClaimReward();
            }
            else
            {
                panel.SetActive(false);
                _onCloseCallback?.Invoke();
                _onCloseCallback = null;
            }
        }
    }
}