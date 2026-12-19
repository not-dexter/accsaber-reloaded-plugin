using System;
using System.Collections.Generic;
using AccSaber.UI.MenuButton.ViewControllers;
using AccSaber.UI.MenuButton.ViewControllers.Objectives.Milestones;
using HMUI;
using Zenject;

#if !NEW_VERSION
using BeatSaberMarkupLanguage;
#endif

namespace AccSaber.UI.MenuButton
{
    internal class AccSaberMainFlowCoordinator : Utils.Safety.SafeFlowCoordinator
    {
        private MainFlowCoordinator _mainFlowCoordinator = null!;

        private AccSaberNewsViewController _accSaberRelationsViewController = null!;
        private AccSaberMenuViewController _accSaberMenuViewController = null!;
        private AccSaberMilestoneViewController _accSaberMilestoneViewController = null!;

        public event Action? OnHubActivated;

        public event Action? OnHubDeactivated;

        public Stack<Action> BackButtonActions { get; } = [];

        protected override FlowCoordinator ParentFlowCoordinator { get; set; } = null!;

        public void PresentFlowCoordinatorSafe(Action? callback = null, bool immediately = false)
        {
            FlowCoordinator parent = _mainFlowCoordinator.YoungestChildFlowCoordinatorOrSelf();

            if (parent is not SoloFreePlayFlowCoordinator)
            {
                Plugin.Log.Warn("Cannot transition when not in the solo menu!");
                return;
            }

            PresentFlowCoordinator(callback, immediately);
        }

        public override void PresentFlowCoordinator(Action? callback = null, bool immediately = false)
        {
            ParentFlowCoordinator = _mainFlowCoordinator.YoungestChildFlowCoordinatorOrSelf();

            void OnCallback()
            {
                OnHubActivated?.Invoke();
                _accSaberMilestoneViewController.UpdateTabs();
                callback?.Invoke();
            }

            base.PresentFlowCoordinator(OnCallback, immediately);
        }

        public override void DismissFlowCoordinator(Action? callback = null, bool immediately = false)
        {
            OnHubDeactivated?.Invoke();
            BackButtonActions.Clear();
            base.DismissFlowCoordinator(callback, immediately);
        }

        // Called immediately when the flow coordinator is activated

        [Inject]
        protected void Construct(MainFlowCoordinator mainFlowCoordinator, AccSaberMenuViewController accSaberMenuViewController, AccSaberMilestoneViewController accSaberMilestoneViewController, AccSaberNewsViewController accSaberRelationsViewController)
        {
            _mainFlowCoordinator = mainFlowCoordinator;
            _accSaberRelationsViewController = accSaberRelationsViewController;
            _accSaberMenuViewController = accSaberMenuViewController;
            _accSaberMilestoneViewController = accSaberMilestoneViewController;
        }

        protected override void DidActivate(bool firstActivation, bool addedToHierarchy, bool screenSystemEnabling)
        {
            if (firstActivation)
            {
                // Sets the title text in the top bar
                SetTitle("Accsaber");
                showBackButton = true;
                ProvideInitialViewControllers(_accSaberMenuViewController, _accSaberRelationsViewController, _accSaberMilestoneViewController);
                OnHubDeactivated += OnDismiss;
            }
        }

        private void OnDestroy() => OnHubDeactivated -= OnDismiss;

        protected override void BackButtonWasPressed(ViewController topViewController)
        {
            if (BackButtonActions.Count > 0)
            {
                BackButtonActions.Pop().Invoke();
#if DEBUG
                Plugin.Log.Info("Back button action popped.");
#endif
            }
            else
            {
                base.BackButtonWasPressed(topViewController);
            }
        }

        private void OnDismiss()
        {
#if NEW_VERSION
            SetRightScreenViewController(null, ViewController.AnimationType.None);
            SetLeftScreenViewController(null, ViewController.AnimationType.None);
            _accSaberRelationsViewController.HideNewsModal();
            _accSaberMilestoneViewController.StopTimer();
#else
            _accSaberRelationsViewController.HideNewsModal();
            _accSaberMilestoneViewController.StopTimer();
            SetRightScreenViewController(null, ViewController.AnimationType.None);
            SetLeftScreenViewController(null, ViewController.AnimationType.None);
#endif
        }

        internal void CloseToMainMenu() => CloseToMainMenu(null);

        internal void CloseToMainMenu(Action? callback = null)
        {
            void Callback()
            {
                if (ParentFlowCoordinator is SoloFreePlayFlowCoordinator)
                {
                    _mainFlowCoordinator.DismissFlowCoordinator(ParentFlowCoordinator, finishedCallback: callback, immediately: true);
                }
            }

            DismissFlowCoordinator(Callback, immediately: true);
        }

        internal void MenuShown()
        {
            OnHubActivated?.Invoke();
            _accSaberMilestoneViewController.UpdateTabs();
        }
    }
}
