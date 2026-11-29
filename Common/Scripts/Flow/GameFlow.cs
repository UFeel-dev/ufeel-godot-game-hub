using UFeel;

namespace GameHub.Common
{
    public static class GameFlow
    {
        public static void ReturnToHub()
        {
            UFeelAPI.SpeechToText.StopDetection();

            if (PlayerScene.ActiveName == SceneNames.Hub)
                return;

            PlayerScene.Reset();
            GameTime.Tree.ChangeSceneToFile(SceneNames.HubPath);
        }

        public static void Quit()
        {
            GameTime.Tree.Quit();
        }
    }
}
