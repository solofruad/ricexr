using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace RiceXR.Tests.EditMode
{
    public class RoomAvailabilityTests
    {
        private const BindingFlags AnyInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags AnyStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        private static Type Runtime(string name) => Type.GetType(name + ", Assembly-CSharp", true);
        private static object GetField(object target, string name) => target.GetType().GetField(name, AnyInstance).GetValue(target);
        private static void SetField(object target, string name, object value) => target.GetType().GetField(name, AnyInstance).SetValue(target, value);
        private static object GetProp(object target, string name) => target.GetType().GetProperty(name, AnyInstance).GetValue(target);
        private static object Call(object target, string name, params object[] args) => target.GetType().GetMethod(name, AnyInstance).Invoke(target, args);

        [TestCase(true, "Device")]
        [TestCase(false, "DeviceWithPrefabFallback")]
        public void RoomSourceSelector_ResolveSource_DependeDeLaPlataforma(bool isHeadset, string expected)
        {
            MethodInfo resolve = Runtime("RoomSourceSelector").GetMethod("ResolveSource", AnyStatic);
            Type sourceType = resolve.GetParameters()[0].ParameterType;
            object configured = Enum.Parse(sourceType, "DeviceWithPrefabFallback");

            object result = resolve.Invoke(null, new[] { configured, isHeadset });

            Assert.That(result.ToString(), Is.EqualTo(expected));
        }

        [UnityTest]
        public IEnumerator SeleccionDePlano_SinHabitacion_MuestraYRetiraElAviso()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            yield return new EnterPlayMode();

            var cameraGo = new GameObject("Camara QA", typeof(Camera));
            cameraGo.tag = "MainCamera";
            cameraGo.transform.position = new Vector3(0f, 1.7f, 0f);

            var spawnerGo = new GameObject("Spawner QA");
            spawnerGo.SetActive(false);
            spawnerGo.AddComponent(Runtime("Meta.XR.MRUtilityKit.PlaneConfigurationSpawner"));

            var flowGo = new GameObject("Flow QA");
            var flow = flowGo.AddComponent(Runtime("GameFlowController"));

            var narrationGo = new GameObject("Narracion QA");
            var narration = narrationGo.AddComponent(Runtime("GameNarrationController"));

            var panelGo = new GameObject("Aviso QA");
            panelGo.SetActive(false);
            var document = panelGo.AddComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/RiceXR/UI/Shared/PanelSettings.asset");
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/RiceXR/UI/Tutorial/TutorialMessage.uxml");
            var panel = panelGo.AddComponent(Runtime("PlayerFacingMessagePanel"));
            var notice = panelGo.AddComponent(Runtime("RoomNoticeController"));
            SetField(notice, "messagePanel", panel);
            panelGo.SetActive(true);

            yield return null;

            var busType = Runtime("GameEventBus");
            var availability = new List<bool>();
            Action<bool> availabilityHandler = availability.Add;
            busType.GetEvent("OnRoomAvailabilityChanged").AddEventHandler(null, availabilityHandler);

            try
            {
                Call(flow, "BeginPlaneSelection");
                Assert.That(GetField(narration, "_selectPlaneRoutine"), Is.Null, "Sin habitación no se debe pedir que se elija un plano.");
                yield return null;

                VisualElement root = document.rootVisualElement.Q<VisualElement>("message-panel");
                Assert.That(availability, Is.EqualTo(new[] { false }));
                Assert.That((bool)GetProp(panel, "IsVisible"), Is.True);
                Assert.That(root.Q<Label>("message-title").text, Is.EqualTo("No encontramos tu habitación"));

                busType.GetMethod("PublishInGameOptionsToggled").Invoke(null, new object[] { true });
                Assert.That(root.style.display.value, Is.EqualTo(DisplayStyle.None));
                busType.GetMethod("PublishInGameOptionsToggled").Invoke(null, new object[] { false });
                Assert.That(root.style.display.value, Is.EqualTo(DisplayStyle.Flex));

                busType.GetMethod("PublishRoomAvailabilityChanged").Invoke(null, new object[] { true });
                Assert.That((bool)GetProp(panel, "IsVisible"), Is.False);
                Assert.That(GetField(narration, "_selectPlaneRoutine"), Is.Not.Null);

                busType.GetMethod("PublishRoomAvailabilityChanged").Invoke(null, new object[] { false });
                Assert.That((bool)GetProp(panel, "IsVisible"), Is.True);
                Assert.That(GetField(flow, "_roomWaitCoroutine"), Is.Not.Null);

                busType.GetMethod("PublishReturnToMenuRequested").Invoke(null, null);
                Assert.That((bool)GetProp(panel, "IsVisible"), Is.False);
                Assert.That(root.style.display.value, Is.EqualTo(DisplayStyle.None));
                Assert.That(GetField(flow, "_roomWaitCoroutine"), Is.Null);
            }
            finally
            {
                busType.GetEvent("OnRoomAvailabilityChanged").RemoveEventHandler(null, availabilityHandler);

                Object.Destroy(panelGo);
                Object.Destroy(flowGo);
                Object.Destroy(narrationGo);
                Object.Destroy(spawnerGo);
                Object.Destroy(cameraGo);
            }

            yield return new ExitPlayMode();
        }
    }
}
