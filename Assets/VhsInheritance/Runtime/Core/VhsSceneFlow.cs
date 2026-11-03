using UnityEngine;
using UnityEngine.SceneManagement;

namespace VhsInheritance
{
    public static class VhsSceneFlow
    {
        public const string MenuScene = "VhsMainMenu";
        public const string SalonScene = "VhsSalon";
        private static string pendingName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { pendingName = null; }

        public static void NewGame(string name)
        {
            pendingName = name;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SalonScene);
        }

        public static void Continue(string slotId)
        {
            VhsSaveSystem.SelectSlot(slotId);
            pendingName = null;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SalonScene);
        }

        public static bool TakeNewGameRequest(out string name)
        {
            name = pendingName;
            pendingName = null;
            return name != null;
        }

        public static void OpenMenu()
        {
            pendingName = null;
            Time.timeScale = 1f;
            SceneManager.LoadScene(MenuScene);
        }
    }
}
