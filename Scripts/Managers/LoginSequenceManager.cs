using UnityEngine;
using Managers;

public class LoginSequenceManager : MonoBehaviour
{
    private void Start()
    {
        StartLoginSequence();
    }

    private void StartLoginSequence()
    {
        Debug.Log("[LoginSequence] Starting Login Sequence...");

        // Step 1: Attendance Check
        if (FindFirstObjectByType<AttendanceManager>() != null)
        {
            FindFirstObjectByType<AttendanceManager>().CheckAttendance(OnAttendanceComplete);
        }
        else
        {
            Debug.LogWarning("[LoginSequence] AttendanceManager not found. Skipping to next step.");
            OnAttendanceComplete();
        }
    }

    private void OnAttendanceComplete()
    {
        Debug.Log("[LoginSequence] Attendance Step Complete. Moving to Idle Reward.");

        // Step 2: Idle Reward Check
        if (IdleRewardManager.Instance != null)
        {
            IdleRewardManager.Instance.CheckOfflineReward(OnIdleRewardComplete);
        }
        else
        {
            AutoSaveManager.Instance.IsAutoSaveEnabled = true;
        }

    }

    private void OnIdleRewardComplete()
    {
        Debug.Log("[LoginSequence] Idle Reward Step Complete. Login Sequence Finished.");
        
        // Enable AutoSave
        if (AutoSaveManager.Instance != null)
        {
            AutoSaveManager.Instance.IsAutoSaveEnabled = true;
            Debug.Log("[LoginSequence] AutoSave Enabled.");
        }
    }
}
