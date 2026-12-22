using UnityEngine;

namespace GameUI
{
    public sealed class TeamWastedController : MonoBehaviour
    {
        [SerializeField] private CarEnterExit seats;
        [SerializeField] private GameObject wastedPanel;
        [SerializeField, Range(0.05f, 1f)] private float slowMotion = 0.25f;

        private CharacterHealth obama;
        private CharacterHealth trump;
        private float previousTimeScale;
        private float previousFixedDeltaTime;
        private float appliedTimeScale;
        private float appliedFixedDeltaTime;

        public bool IsWasted { get; private set; }

        private void Awake()
        {
            if (wastedPanel) wastedPanel.SetActive(false);
        }

        private void Update()
        {
            if (!seats || !seats.GameplayStarted || seats.players.Length < 2) return;

            // CarEnterExit can add health after Awake and keeps seated players inactive.
            if (!obama && seats.players[0].playerObj)
                obama = seats.players[0].playerObj.GetComponent<CharacterHealth>();
            if (!trump && seats.players[1].playerObj)
                trump = seats.players[1].playerObj.GetComponent<CharacterHealth>();

            bool bothDown = !MissionVictory.IsShowing && obama && trump && obama.isDead && trump.isDead;
            if (bothDown != IsWasted) SetWasted(bothDown);
        }

        private void SetWasted(bool wasted)
        {
            IsWasted = wasted;
            if (wastedPanel) wastedPanel.SetActive(wasted);

            if (wasted)
            {
                previousTimeScale = Time.timeScale;
                previousFixedDeltaTime = Time.fixedDeltaTime;
                appliedTimeScale = previousTimeScale * slowMotion;
                appliedFixedDeltaTime = previousFixedDeltaTime * slowMotion;
                Time.timeScale = appliedTimeScale;
                Time.fixedDeltaTime = appliedFixedDeltaTime;
            }
            else
            {
                if (Mathf.Approximately(Time.timeScale, appliedTimeScale)) Time.timeScale = previousTimeScale;
                if (Mathf.Abs(Time.fixedDeltaTime - appliedFixedDeltaTime) < 0.00001f) Time.fixedDeltaTime = previousFixedDeltaTime;
            }
        }

        private void OnDisable()
        {
            if (IsWasted) SetWasted(false);
        }
    }
}
