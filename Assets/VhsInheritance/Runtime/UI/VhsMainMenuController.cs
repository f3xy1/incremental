using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace VhsInheritance
{
    public sealed partial class VhsMainMenuController : MonoBehaviour
    {
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private Button newGameButton, continueButton, savesButton, settingsButton, exitButton;
        [SerializeField] private GameObject saveManagementPanel, settingsPanel, deleteConfirmation;
        [SerializeField] private Button browserClose, browserContinue, browserNew, browserRename, browserDelete;
        [SerializeField] private Button deleteConfirm, deleteCancel, settingsClose;
        [SerializeField] private RectTransform saveListContent;
        [SerializeField] private VhsSaveSlotRow rowPrefab;
        [SerializeField] private TextMeshProUGUI saveInfoText, deleteInfoText;
        [SerializeField] private VhsNameDialog nameDialog, renameDialog;
        private string selectedId;

        private void Awake()
        {
            Time.timeScale = 1f;
            mainMenuPanel.SetActive(true);
            saveManagementPanel.SetActive(false);
            settingsPanel.SetActive(false);
            deleteConfirmation.SetActive(false);
            nameDialog.Close();
            renameDialog.Close();
            newGameButton.onClick.AddListener(NewGame);
            continueButton.onClick.AddListener(OpenSaveManagement);
            savesButton.onClick.AddListener(OpenSaveManagement);
            settingsButton.onClick.AddListener(() => settingsPanel.SetActive(true));
            exitButton.onClick.AddListener(Quit);
            browserClose.onClick.AddListener(() => saveManagementPanel.SetActive(false));
            browserNew.onClick.AddListener(NewGame);
            browserContinue.onClick.AddListener(ContinueSelected);
            browserRename.onClick.AddListener(RenameSelected);
            browserDelete.onClick.AddListener(AskDelete);
            deleteCancel.onClick.AddListener(() => deleteConfirmation.SetActive(false));
            deleteConfirm.onClick.AddListener(DeleteSelected);
            settingsClose.onClick.AddListener(() => settingsPanel.SetActive(false));
            selectedId = VhsSaveSystem.ActiveSlotId;
            continueButton.interactable = VhsSaveSystem.HasSave();
        }

        private void Update()
        {
            if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (nameDialog.IsOpen) nameDialog.Close();
            else if (renameDialog.IsOpen) renameDialog.Close();
            else if (deleteConfirmation.activeSelf) deleteConfirmation.SetActive(false);
            else if (settingsPanel.activeSelf) settingsPanel.SetActive(false);
            else saveManagementPanel.SetActive(false);
        }

        public void NewGame() => nameDialog.Open("Как назвать ваш салон", "", VhsSceneFlow.NewGame);

        public void OpenSaveManagement()
        {
            saveManagementPanel.SetActive(true);
            RefreshSaveList();
        }

        private void RefreshSaveList()
        {
            // Deactivate immediately; Destroy completes at end of frame.
            foreach (Transform child in saveListContent) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            var slots = VhsSaveSystem.ListSlots();
            if (!slots.Any(x => x.id == selectedId)) selectedId = slots.FirstOrDefault()?.id;
            foreach (var slot in slots)
            {
                var row = Instantiate(rowPrefab, saveListContent);
                row.gameObject.SetActive(true);
                row.Bind(slot, slot.id == selectedId, Select);
            }
            var selected = slots.FirstOrDefault(x => x.id == selectedId);
            saveInfoText.richText = false;
            saveInfoText.text = selected == null ? "Здесь будут ваши салоны.\n\nНачните новую игру, чтобы создать первый слот." : selected.isCorrupt ?
                "Этот файл сохранения повреждён.\nВыберите другой слот или удалите этот." :
                $"{selected.name}\n\nДень {selected.day} · {VhsNames.Phase(selected.phase)}\nВ кассе: ${selected.money}\n\nСохранено: {LocalTime(selected.savedUtc)}\n\nУлучшения, полки и кассеты хранятся отдельно для каждого салона.";
            browserContinue.interactable = browserRename.interactable = selected != null && !selected.isCorrupt;
            browserDelete.interactable = selected != null;
            continueButton.interactable = slots.Any(x => !x.isCorrupt);
        }

        private static string LocalTime(string utc) => DateTime.TryParse(utc, out DateTime time) ? time.ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "—";
        private void Select(string id) { selectedId = id; RefreshSaveList(); }
        public void ContinueSelected()
        {
            if (selectedId == null) return;
            try { VhsSceneFlow.Continue(selectedId); }
            catch (Exception e) when (e is System.IO.IOException || e is ArgumentException || e is UnauthorizedAccessException)
            { saveInfoText.text = e.Message; }
        }
        private void RenameSelected()
        {
            var slot = VhsSaveSystem.ListSlots().FirstOrDefault(x => x.id == selectedId);
            if (slot == null) return;
            renameDialog.Open("Переименовать салон", "", name => { VhsSaveSystem.RenameSlot(slot.id, name); RefreshSaveList(); });
        }
        private void AskDelete()
        {
            var slot = VhsSaveSystem.ListSlots().FirstOrDefault(x => x.id == selectedId);
            if (slot == null) return;
            deleteInfoText.richText = false;
            deleteInfoText.text = $"Удалить \"{slot.name}\"?";
            deleteConfirmation.SetActive(true);
        }
        private void DeleteSelected()
        {
            try { VhsSaveSystem.DeleteSlot(selectedId); deleteConfirmation.SetActive(false); RefreshSaveList(); }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            { deleteInfoText.text = "Не удалось удалить: " + e.Message; }
        }
        private static void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
