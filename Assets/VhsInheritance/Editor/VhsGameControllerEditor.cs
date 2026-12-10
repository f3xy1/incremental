using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace VhsInheritance.Editor
{
    [CustomEditor(typeof(VhsGameController))]
    public sealed class VhsGameControllerEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var game = (VhsGameController)target;
            var root = new VisualElement();
            var moneyField = new IntegerField("Деньги игрока ($)")
            {
                name = "vhs-debug-money",
                isDelayed = true,
                tooltip = "Отладка в Play Mode: введите новый баланс и нажмите Enter."
            };
            moneyField.AddToClassList(BaseField<int>.alignedFieldUssClassName);
            moneyField.RegisterValueChangedCallback(change =>
            {
                if (game == null) return;

                game.DebugSetMoney(change.newValue);
                moneyField.SetValueWithoutNotify(game.CurrentSave?.totalMoney ?? 0);
            });

            void RefreshMoney()
            {
                var save = EditorApplication.isPlaying && game != null ? game.CurrentSave : null;
                moneyField.SetEnabled(save != null);
                if (moneyField.focusController?.focusedElement is VisualElement focused &&
                    (focused == moneyField || moneyField.Contains(focused))) return;

                int balance = save?.totalMoney ?? 0;
                if (moneyField.value != balance) moneyField.SetValueWithoutNotify(balance);
            }

            root.Add(moneyField);
            RefreshMoney();
            moneyField.schedule.Execute(RefreshMoney).Every(200);
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            return root;
        }
    }
}
