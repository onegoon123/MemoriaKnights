/*using Systems.tool;
using ui;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

namespace Systems.manager
{
    public class UIManager : AbstractSingleton<UIManager>
    {
        [Header("BossHPBar")]
        [SerializeField] private GameObject bossHPBar;
        [SerializeField] private Image whiteSlider;
        [SerializeField] private Image redSlider;
        [SerializeField] private float reduceDuration = 0.5f;
        [SerializeField] private CanvasGroup bossText; // �ӽ� ���� ����

        [Header("StageDistance")]
        [SerializeField] private GameObject stageDistance;
        [SerializeField] private Image distance;
        [SerializeField] private GameObject[] distanceIcon;
        [SerializeField] private TextMeshProUGUI stageText;

        [Header("ResourcesBar")]
        [SerializeField] private TMP_Text goldText;
        [SerializeField] private Image goldIcon;

        [Header("Menus")]
        [SerializeField] private CanvasGroup[] menus;
        [SerializeField] private Button[] menuButtons;
        private int currentMenu = 2;

        [Header("Gold Collecting")]
        private ObjectPooling<CollectingController> goldCollectingPool;
        [SerializeField] private GameObject goldCollectingPrefab;
        [SerializeField] private int currentGold = 0;


        protected override void Awake()
        {
            base.Awake();
            goldCollectingPool = new ObjectPooling<CollectingController>(goldCollectingPrefab, transform, 5);
        }

        #region 웨이브&보스
        public void NormalWave(int stage, int allStage, int dungeon)
        {
            string regionName = "��õ ��";
            stageText.text = $"{dungeon}-{stage} {regionName}";

            float progress = Mathf.Clamp01((stage - 0.33f) / allStage);
            distance.DOFillAmount(progress, 0.5f).SetEase(Ease.OutQuad);

            DOVirtual.DelayedCall(0.2f, () =>
            {
                new UIAnimation(distanceIcon[stage - 1], UIAnimationType.ScaleIn, 0.5f).Play();
            });
        }

        public void BossWave()
        {
            if (GameManager.isBoss)
            {
                bossText.gameObject.SetActive(true); // �ӽ� �ִϸ��̼�
                bossText.alpha = 0f;

                Sequence bossIntroSequence = DOTween.Sequence();

                bossIntroSequence.Append(bossText.DOFade(1f, 0.3f))
                                 .Append(bossText.DOFade(0f, 0.3f))
                                 .Append(bossText.DOFade(1f, 0.3f))
                                 .Append(bossText.DOFade(0f, 0.3f));

                bossIntroSequence.OnComplete(() =>
                {
                    whiteSlider.fillAmount = redSlider.fillAmount = 1;
                    bossText.gameObject.SetActive(false); // �ӽ� �ִϸ��̼�
                    bossHPBar.SetActive(true);
                    stageDistance.SetActive(false);
                    new UIAnimation(bossHPBar, UIAnimationType.Slide, 0.8f, Vector2.up, 250f).Play();
                });
            }
            else
            {
                stageDistance.SetActive(true);
                bossHPBar.SetActive(false);
                new UIAnimation(stageDistance, UIAnimationType.Slide, 0.8f, Vector2.up, 250f).Play();

                for (int i = 0; i < distanceIcon.Length; i++)
                    distanceIcon[i].transform.localScale = Vector3.zero;
            }
        }

        public void BossHealthValue(float value)
        {
            redSlider.fillAmount = value;

            // ���� Ʈ�� ����
            DOTween.Kill(whiteSlider);

            if (whiteSlider.fillAmount > value)
            {
                whiteSlider.DOFillAmount(value, reduceDuration)
                           .SetEase(Ease.OutQuad)
                           .SetTarget(whiteSlider);
            }
            else
            {
                whiteSlider.fillAmount = value;
            }
        }
        #endregion

        #region 골드
        public void AddGold(int gold, Vector3 pos)
        {
            SetGoldText(gold);
            GoldCollecting(pos);
        }
        private void GoldCollecting(Vector3 pos, int count = 10)
        {
            goldCollectingPool.GetOrCreate().Collecting(pos, goldIcon.rectTransform.position, count);
        }
        private void SetGoldText(int gold)
        {
            DOTween.Kill(goldText.transform);
            DOTween.Kill(goldText);

            Sequence sequence = DOTween.Sequence();
            sequence.AppendInterval(0.9f);
            sequence.Append(goldText.DOCounter(currentGold, currentGold + gold, 0.5f).SetEase(Ease.OutExpo));
            sequence.Join(goldText.transform.DOShakePosition(0.5f, 10));
            sequence.Join(goldText.DOColor(Color.white, .3f));
            sequence.Insert(1.2f, goldText.DOColor(Color.black, .15f));
            sequence.Play();

            currentGold += gold;
        }

        #endregion

        #region 메뉴
        public void OnMenuButtonClick(int index)
        {
            if (currentMenu == index) return;
            CloseMenu(currentMenu);
            DeselectButton(currentMenu);
            OpenMenu(index);
            SelectButton(index);
            currentMenu = index;
            //StartCoroutine(ButtonsPause());
        }

        private void CloseMenu(int index)
        {
            CanvasGroup menu;
            menu = menus[index];
            menu.DOFade(0, .25f).SetEase(Ease.InQuad);
            menu.transform.DOLocalMoveY(-1200, .25f).SetEase(Ease.InQuad);
            menu.blocksRaycasts = false;
        }
        private void OpenMenu(int index)
        {
            CanvasGroup menu;
            menu = menus[index];
            menu.DOFade(1, .25f).SetEase(Ease.OutQuad);
            menu.transform.DOLocalMoveY(0, .25f).SetEase(Ease.OutQuad);
            menu.blocksRaycasts = true;
        }

        private void SelectButton(int index)
        {
            Button button;
            button = menuButtons[index];
            button.interactable = false;

            DOTween.Kill(button.transform);
            Tweener tweener = button.transform.DOShakeScale(.2f, .5f, 5, 0, true, ShakeRandomnessMode.Harmonic);
            button.transform.DOLocalMoveY(32.0f, .2f).SetEase(Ease.OutQuad);
        }
        private void DeselectButton(int index)
        {
            Button button;
            button = menuButtons[index];
            button.interactable = true;

            button.transform.localScale = Vector3.one;
            button.transform.DOLocalMoveY(0.0f, .2f).SetEase(Ease.OutQuad);
        }
        #endregion

#if UNITY_EDITOR
        [ContextMenu("Reset")]
        public void UIReset()
        {
            SetMenu(2);
        }
        [ContextMenu("Menu0")]
        public void UIMenu0()
        {
            SetMenu(0);
        }
        private void SetMenu(int m)
        {
            CanvasGroup menu;
            menu = menus[m];
            menu.transform.localPosition = Vector3.zero;
            menu.alpha = 1;
            menu.blocksRaycasts = true;

            Button button;
            button = menuButtons[m];
            button.interactable = false;
            Vector3 pos = button.transform.localPosition;
            pos.y = 32;
            button.transform.localPosition = pos;

            for (int i = 0 ; i < menus.Length ; i++)
            {
                if (i == m) continue;

                menu = menus[i];
                menu.transform.localPosition = Vector3.down * 800;
                menu.alpha = 0;
                menu.blocksRaycasts = false;

                button = menuButtons[i];
                button.interactable = true;
                pos = button.transform.localPosition;
                pos.y = 0;
                button.transform.localPosition = pos;
            }
        }
#endif
    }
}*/