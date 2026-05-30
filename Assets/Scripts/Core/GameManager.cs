using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AIAction
{
    /// <summary>High-level run state.</summary>
    public enum GameState
    {
        Playing,
        GameOver
    }

    /// <summary>
    /// Singleton game-state hub: score, live-enemy count, elapsed time, and run state.
    /// Pure logic only — no UI, input, or physics. The bootstrap assigns <see cref="Player"/>;
    /// actors and HUD read state and subscribe to the events here.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        /// <summary>The active instance, set in Awake. Duplicates destroy themselves.</summary>
        public static GameManager Instance { get; private set; }

        /// <summary>Current run state. Starts in <see cref="GameState.Playing"/>.</summary>
        public GameState State { get; private set; } = GameState.Playing;

        /// <summary>Accumulated score.</summary>
        public int Score { get; private set; }

        /// <summary>Number of currently live enemies.</summary>
        public int EnemiesAlive { get; private set; }

        /// <summary>Seconds elapsed while Playing (drives spawn ramp / HUD timer).</summary>
        public float ElapsedTime { get; private set; }

        /// <summary>Player transform, assigned by the bootstrap. Read by enemies for tracking.</summary>
        public Transform Player { get; set; }

        /// <summary>Fired when Score changes. Carries the new score.</summary>
        public event Action<int> OnScoreChanged;

        /// <summary>Fired when the live-enemy count changes. Carries the new count.</summary>
        public event Action<int> OnEnemiesAliveChanged;

        /// <summary>Fired when State changes. Carries the new state.</summary>
        public event Action<GameState> OnStateChanged;

        private void Awake()
        {
            // Enforce singleton: the first instance wins, later ones remove themselves.
            // We do NOT touch Instance when destroying a duplicate, so the original stays intact.
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            // Release the static reference only if we are the live instance, so a
            // destroyed duplicate never nulls out the real one.
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            // Time only advances during active play; frozen on game over.
            if (State == GameState.Playing)
            {
                ElapsedTime += Time.deltaTime;
            }
        }

        /// <summary>Adds to the score while Playing only, then notifies listeners.</summary>
        public void AddScore(int amount)
        {
            if (State != GameState.Playing)
            {
                return;
            }

            Score += amount;
            OnScoreChanged?.Invoke(Score);
        }

        /// <summary>Increments the live-enemy count and notifies listeners.</summary>
        public void RegisterEnemy()
        {
            EnemiesAlive++;
            OnEnemiesAliveChanged?.Invoke(EnemiesAlive);
        }

        /// <summary>Decrements the live-enemy count (never below 0) and notifies listeners.</summary>
        public void UnregisterEnemy()
        {
            // Guard against underflow if Unregister is ever called more than Register.
            EnemiesAlive = Mathf.Max(0, EnemiesAlive - 1);
            OnEnemiesAliveChanged?.Invoke(EnemiesAlive);
        }

        /// <summary>
        /// Transitions to GameOver and notifies listeners. Idempotent —
        /// repeated calls after the first do nothing.
        /// </summary>
        public void TriggerGameOver()
        {
            if (State == GameState.GameOver)
            {
                return;
            }

            State = GameState.GameOver;
            OnStateChanged?.Invoke(State);
        }

        /// <summary>Reloads the active scene to restart the run.</summary>
        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
