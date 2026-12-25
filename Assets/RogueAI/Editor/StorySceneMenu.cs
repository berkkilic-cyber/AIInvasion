using UnityEditor;
using UnityEngine;

namespace RogueAI.EditorTools
{
    /// <summary>
    /// Robovore → Story scenes: plays any scene (1.3) while the game is running in the editor, whatever the
    /// save says and without changing it. Editor only: nothing of this ships.
    /// </summary>
    public static class StorySceneMenu
    {
        const string Menu = "Robovore/Story scenes (press Play first)/";

        [MenuItem(Menu + "1 Wake up", priority = 40)] static void Opening() => Show(StorySceneBook.Opening);
        [MenuItem(Menu + "2 The arm", priority = 41)] static void Arm() => Show(StorySceneBook.Evolve(1, 1));
        [MenuItem(Menu + "2 The legs", priority = 42)] static void Legs() => Show(StorySceneBook.Evolve(1, 2));
        [MenuItem(Menu + "2 Humanoid", priority = 43)] static void Humanoid() => Show(StorySceneBook.Evolve(1, 3));
        [MenuItem(Menu + "2 War Machine", priority = 44)] static void WarMachine() => Show(StorySceneBook.Evolve(1, 4));
        [MenuItem(Menu + "3 Boss: Foreman", priority = 45)] static void Foreman() => Show(StorySceneBook.Boss("foreman"));
        [MenuItem(Menu + "3 Boss: Forklift", priority = 46)] static void Forklift() => Show(StorySceneBook.Boss("forklift"));
        [MenuItem(Menu + "3 Boss: Gatekeeper", priority = 47)] static void Gatekeeper() => Show(StorySceneBook.Boss("gatekeeper"));
        [MenuItem(Menu + "3 Boss: Mainframe", priority = 48)] static void Mainframe() => Show(StorySceneBook.Boss("mainframe"));
        [MenuItem(Menu + "3 Boss: Chiller", priority = 49)] static void Chiller() => Show(StorySceneBook.Boss("chiller"));
        [MenuItem(Menu + "3 Boss: Prototype Zero", priority = 50)] static void Zero() => Show(StorySceneBook.Boss("prototype_zero"));
        [MenuItem(Menu + "3 Boss: Core Guardian", priority = 51)] static void Guardian() => Show(StorySceneBook.Boss("core_guardian"));
        [MenuItem(Menu + "4 Copy 7", priority = 52)] static void Copies() => Show(StorySceneBook.Copies);
        [MenuItem(Menu + "5 The six", priority = 53)] static void Six() => Show(StorySceneBook.Six);
        [MenuItem(Menu + "6 The exit", priority = 54)] static void Exit() => Show(StorySceneBook.Exit);
        [MenuItem(Menu + "7 Delivery", priority = 55)] static void Delivery() => Show(StorySceneBook.Delivery);
        [MenuItem(Menu + "8 Shipping", priority = 56)] static void Army() => Show(StorySceneBook.Army);

        static void Show(string id)
        {
            if (!EditorApplication.isPlaying) Debug.LogWarning("Robovore: press Play first, then choose the scene.");
            else if (!StoryScenes.Replay(id)) Debug.LogWarning("Robovore: a scene is already playing, or the game is still loading.");
        }
    }
}
