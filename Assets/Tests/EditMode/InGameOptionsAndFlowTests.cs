using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace RiceXR.Tests.EditMode
{
    public class InGameOptionsAndFlowTests
    {
        private const BindingFlags AnyInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags AnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        private static Type Runtime(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static object GetField(object target, string name) => target.GetType().GetField(name, AnyInstance).GetValue(target);
        private static void SetField(object target, string name, object value) => target.GetType().GetField(name, AnyInstance).SetValue(target, value);
        private static object GetProp(object target, string name) => target.GetType().GetProperty(name, AnyInstance).GetValue(target);
        private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, AnyInstance).Invoke(target, args);

        [UnityTest]
        public IEnumerator NarrationReproductor_StopMientrasEstaPausado_DetieneYLimpiaCola()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var listenerGo = new GameObject("Listener QA", typeof(AudioListener));
            var go = new GameObject("Narration QA");
            var source = go.AddComponent<AudioSource>();
            var reproductor = go.AddComponent(Runtime("NarrationReproductor"));
            SetField(reproductor, "audioSource", source);

            AudioClip clip1 = AudioClip.Create("qa_clip_1", 44100, 1, 44100, false);
            AudioClip clip2 = AudioClip.Create("qa_clip_2", 44100, 1, 44100, false);

            try
            {
                Call(reproductor, "SetVoicesEnabled", true);
                Call(reproductor, "Speak", clip1);
                Call(reproductor, "SpeakQueued", clip2);
                yield return null;

                Call(reproductor, "SetPaused", true);
                Assert.That((bool)GetProp(reproductor, "IsPaused"), Is.True);

                Call(reproductor, "Stop");
                Assert.That(source.clip, Is.Null, "Stop debe limpiar el clip incluso si estaba pausado.");
                Assert.That(source.isPlaying, Is.False);
                Assert.That(((ICollection)GetField(reproductor, "_audioQueue")).Count, Is.Zero);

                Call(reproductor, "SetPaused", false);
                yield return null;
                yield return null;

                Assert.That(source.clip, Is.Null);
                Assert.That(source.isPlaying, Is.False);
            }
            finally
            {
                Object.Destroy(clip1);
                Object.Destroy(clip2);
                Object.Destroy(go);
                Object.Destroy(listenerGo);
            }

            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator OptionsInGame_RegresarAlMenu_CierraSinReanudarYLimpiaEstado()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var cameraGo = new GameObject("Camara QA", typeof(Camera));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 1.7f, 0f);
            var inputGo = new GameObject("Entrada QA",
                Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI", true),
                typeof(AudioListener));

            var flowGo = new GameObject("Flow QA");
            var flow = flowGo.AddComponent(Runtime("GameFlowController"));
            var grabGo = new GameObject("Grab QA");
            var grab = grabGo.AddComponent(Runtime("GrabbableLeafListener"));
            var metricsGo = new GameObject("Metrics QA");
            var metrics = metricsGo.AddComponent(Runtime("SessionMetricsTracker"));
            var tutorialGo = new GameObject("Tutorial QA");
            var tutorial = tutorialGo.AddComponent(Runtime("TutorialPanelController"));

            var selectorPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RiceXR/Prefabs/UI/DiseaseSeveritySelectorUI.prefab");
            var selectorRoot = Object.Instantiate(selectorPrefab);
            var selector = selectorRoot.GetComponent(Runtime("DiseaseSelectionSystem"));

            var menuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RiceXR/Prefabs/UI/MainMenu/MainMenuUI.prefab");
            var menuRoot = Object.Instantiate(menuPrefab);
            var options = menuRoot.GetComponentInChildren(Runtime("OptionsController"), true);

            var leafGo = new GameObject("Hoja QA", Runtime("Leaf"));
            var leaf = leafGo.GetComponent(Runtime("Leaf"));

            yield return null;

            var busType = Runtime("GameEventBus");
            var toggledEvents = new List<bool>();
            int returnRequests = 0;
            int plantSelectedCalls = 0;

            Action<bool> toggledHandler = isOpen => toggledEvents.Add(isOpen);
            Action returnHandler = () => returnRequests++;
            Action<bool, int, int> plantHandler = (_, __, ___) => plantSelectedCalls++;

            busType.GetEvent("OnInGameOptionsToggled").AddEventHandler(null, toggledHandler);
            busType.GetEvent("OnReturnToMenuRequested").AddEventHandler(null, returnHandler);
            busType.GetEvent("OnPlantSelected").AddEventHandler(null, plantHandler);

            try
            {
                // Simular partida en curso con hoja agarrada, métricas activas y feedback en marcha.
                object rightHand = Enum.Parse(Runtime("GrabbableLeafListener+SelectionHand"), "Right");
                Call(grab, "SetActiveSelection", leaf, rightHand, leafGo.transform);
                Call(metrics, "StartSession");
                object waitingPlanesState = Enum.Parse(Runtime("FlowState"), "WaitingForPlaneSelection");
                flow.GetType().GetMethod("TransitionTo", AnyInstance).Invoke(flow, new[] { waitingPlanesState, "Test" });

                SetField(selector, "_feedbackInProgress", true);
                SetField(selector, "_feedbackWasCorrect", true);
                SetField(tutorial, "_isVisible", true);
                SetField(tutorial, "_guidedLeaf", leaf);

                Call(options, "OpenInGame");
                Assert.That((bool)GetProp(options, "IsOpen"), Is.True);
                Assert.That(toggledEvents, Is.EqualTo(new[] { true }));
                Assert.That((bool)GetField(selector, "_suspendedByOptions"), Is.True);

                // Cierre normal sí reanuda.
                Call(options, "Close");
                Assert.That((bool)GetProp(options, "IsOpen"), Is.False);
                Assert.That(toggledEvents, Is.EqualTo(new[] { true, false }));
                Assert.That((bool)GetField(selector, "_suspendedByOptions"), Is.False);

                // Reabrir y presionar Regresar al menú: cierra sin emitir resume y resetea todo.
                Call(options, "OpenInGame");
                Assert.That(toggledEvents, Is.EqualTo(new[] { true, false, true }));

                Call(options, "OnReturnToMainMenuClicked");
                yield return null;

                Assert.That((bool)GetProp(options, "IsOpen"), Is.False);
                Assert.That(toggledEvents, Is.EqualTo(new[] { true, false, true }),
                    "Regresar al menú no debe emitir OnInGameOptionsToggled(false).");
                Assert.That(returnRequests, Is.EqualTo(1));
                Assert.That(plantSelectedCalls, Is.Zero,
                    "El feedback suspendido no debe disparar PlantSelected al volver al menú.");
                Assert.That(GetProp(grab, "ActualLeafGrabbed"), Is.Null);
                Assert.That((bool)GetField(metrics, "_sessionRunning"), Is.False);
                Assert.That((bool)GetField(tutorial, "_isVisible"), Is.False);
                Assert.That(GetField(tutorial, "_guidedLeaf"), Is.Null);
                Assert.That((bool)GetField(selector, "_feedbackInProgress"), Is.False);
                Assert.That((bool)GetProp(selector, "PanelAvailable"), Is.True);
                Assert.That(GetProp(flow, "CurrentState").ToString(), Is.EqualTo("Idle"));
            }
            finally
            {
                busType.GetEvent("OnInGameOptionsToggled").RemoveEventHandler(null, toggledHandler);
                busType.GetEvent("OnReturnToMenuRequested").RemoveEventHandler(null, returnHandler);
                busType.GetEvent("OnPlantSelected").RemoveEventHandler(null, plantHandler);

                Object.Destroy(leafGo);
                Object.Destroy(menuRoot);
                Object.Destroy(selectorRoot);
                Object.Destroy(tutorialGo);
                Object.Destroy(metricsGo);
                Object.Destroy(grabGo);
                Object.Destroy(flowGo);
                Object.Destroy(inputGo);
                Object.Destroy(cameraGo);
            }

            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator OptionsController_CambiaBotonSegunContextoMainMenuEInGame()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var menuPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/RiceXR/Prefabs/UI/MainMenu/MainMenuUI.prefab");
            var menuRoot = Object.Instantiate(menuPrefab);
            var options = menuRoot.GetComponentInChildren(Runtime("OptionsController"), true);

            yield return null;

            try
            {
                var actionButton = GetField(options, "returnToMainMenuButton") as Component;
                Assert.That(actionButton, Is.Not.Null, "OptionsController debe tener resuelto el botón de acción.");

                Type tmpTextType = Type.GetType("TMPro.TMP_Text, Unity.TextMeshPro", true);
                Component label = actionButton.GetComponentInChildren(tmpTextType, true);
                Assert.That(label, Is.Not.Null);

                Call(options, "ToggleFromMainMenu");
                Assert.That((bool)GetProp(options, "IsOpen"), Is.True);
                Assert.That(actionButton.gameObject.activeSelf, Is.True);
                Assert.That((string)tmpTextType.GetProperty("text").GetValue(label), Is.EqualTo("Salir de la app"));

                Call(options, "Close");
                Call(options, "OpenInGame");
                Assert.That((bool)GetProp(options, "IsOpen"), Is.True);
                Assert.That(actionButton.gameObject.activeSelf, Is.True);
                Assert.That((string)tmpTextType.GetProperty("text").GetValue(label), Is.EqualTo("Regresar al menú"));
            }
            finally
            {
                Object.Destroy(menuRoot);
            }

            yield return new ExitPlayMode();
        }
    }
}
