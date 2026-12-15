// --------------------------------------------------------------------------------------------------------------------
//  <copyright file="OpenTab.razor.cs" company="Starion Group S.A.">
//     Copyright (c) 2023-2026 Starion Group S.A.
//
//     This file is part of COMET WEB Community Edition
//     The COMET WEB Community Edition is the Starion Group Web Application implementation of ECSS-E-TM-10-25 Annex A and Annex C.
// 
//     The COMET WEB Community Edition is free software; you can redistribute it and/or
//     modify it under the terms of the GNU Affero General Public
//     License as published by the Free Software Foundation; either
//     version 3 of the License, or (at your option) any later version.
// 
//     The COMET WEB Community Edition is distributed in the hope that it will be useful,
//     but WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU
//    Affero General Public License for more details.
// 
//    You should have received a copy of the GNU Affero General Public License
//    along with this program.  If not, see <http://www.gnu.org/licenses/>.
//  </copyright>
//  --------------------------------------------------------------------------------------------------------------------

namespace COMETwebapp.Components.Tabs
{
    using CDP4Common.EngineeringModelData;

    using COMET.Web.Common.Components;
    using COMET.Web.Common.Extensions;

    using COMETwebapp.Model;
    using COMETwebapp.ViewModels.Components.Common.OpenTab;
    using COMETwebapp.ViewModels.Pages;

    using Microsoft.AspNetCore.Components;

    using ReactiveUI;

    /// <summary>
    /// Component used to open an <see cref="EngineeringModel" /> tab
    /// </summary>
    public partial class OpenTab : OpenModel
    {
        /// <summary>
        /// The <see cref="IOpenTabViewModel" />
        /// </summary>
        [Inject]
        public new IOpenTabViewModel ViewModel { get; set; }

        /// <summary>
        /// Gets or sets the action to be executed when the component is closed. If not set, the cancel button will be hidden
        /// </summary>
        [Parameter]
        public Action OnCancel { get; set; }

        /// <summary>
        /// Gets or sets the action to be executed when the open tab operation is finished
        /// </summary>
        [Parameter]
        public Action OnTabOpened { get; set; }

        /// <summary>
        /// Gets or sets the panel to open the new tab, if any
        /// </summary>
        [Parameter]
        public TabPanelInformation Panel { get; set; }

        /// <summary>
        /// Gets the condition to check if the selected application thing type is an <see cref="EngineeringModel" />
        /// </summary>
        private bool IsEngineeringModelView => this.ViewModel.SelectedApplication?.ThingTypeOfInterest == typeof(EngineeringModel);

        /// <summary>
        /// Gets the condition to check if the selected application thing type is an <see cref="Iteration" />
        /// </summary>
        private bool IsIterationView => this.ViewModel.SelectedApplication?.ThingTypeOfInterest == typeof(Iteration);

        /// <summary>
        /// Gets a value indicating whether the selected domain is different from the iteration's currently active domain
        /// </summary>
        public bool IsSelectedDomainDifferentFromActiveDomain => this.ViewModel.IsCurrentIterationOpened &&
                                                                 this.ViewModel.SelectedDomainOfExpertise != null &&
                                                                 this.ViewModel.SelectedIterationDomainOfExpertise != null &&
                                                                 this.ViewModel.SelectedDomainOfExpertise.Iid != this.ViewModel.SelectedIterationDomainOfExpertise.Iid;

        /// <summary>
        /// Gets the header text displayed at the top of the form
        /// </summary>
        public string HeaderText => this.ViewModel.SelectedEngineeringModel == null ? "You have no model selected" : "Model selected";

        /// <summary>
        /// Gets the subtitle text displayed at the top of the form
        /// </summary>
        public string SubtitleText => this.ViewModel.SelectedEngineeringModel == null ? "Select a model to start working on it" : "Select options to start working on it";

        /// <summary>
        /// Asserts that the open-tab form has rendered and its combo boxes are interactive. Exposed to the DOM as the
        /// application-owned <c>data-app-ready</c> readiness marker the end-to-end tests wait on before opening a combo,
        /// so the tests no longer depend on a third-party "editor loaded" attribute.
        /// </summary>
        private bool formReady;

        /// <summary>
        /// Method invoked when the component is ready to start, having received its
        /// initial parameters from its parent in the render tree.
        /// </summary>
        protected override void OnInitialized()
        {
            this.Initialize(this.ViewModel);
            this.Disposables.Add(this.WhenAnyValue(x => x.ViewModel.SelectedApplication).SubscribeAsync(_ => this.InvokeAsync(this.StateHasChanged)));
        }

        /// <summary>
        /// Method invoked after each time the component has been rendered interactively. Publishes the application-owned
        /// <c>data-app-ready</c> readiness marker once the combo boxes have rendered at least once (so DevExpress has had
        /// a render cycle to attach their client-side scripts).
        /// </summary>
        /// <param name="firstRender">Set to <c>true</c> if this is the first time the method has been invoked.</param>
        /// <returns>A <see cref="Task" /></returns>
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (firstRender)
            {
                this.formReady = true;
                await this.InvokeAsync(this.StateHasChanged);
            }
        }

        /// <summary>
        /// Verifies that all required field are selected
        /// </summary>
        /// <returns>True if all required field are selected</returns>
        protected override bool AreRequiredFieldSelected()
        {
            if (!this.IsEngineeringModelView && !this.IsIterationView)
            {
                return this.ViewModel.SelectedApplication != null;
            }

            if (this.IsEngineeringModelView)
            {
                return this.ViewModel.SelectedEngineeringModel != null && this.ViewModel.SelectedDomainOfExpertise != null;
            }

            return base.AreRequiredFieldSelected() && this.ViewModel.SelectedApplication != null;
        }

        /// <summary>
        /// Opens a model and navigates to the selected application/view, or says why that failed and stays on the form
        /// </summary>
        /// <returns>A <see cref="Task" /></returns>
        private async Task OpenModelAndNavigateToView()
        {
            var result = await this.ViewModel.OpenTab(this.Panel);
            this.ErrorMessage = result.IsFailed ? string.Join(", ", result.Errors.Select(x => x.Message)) : string.Empty;
            await this.InvokeAsync(this.StateHasChanged);

            if (result.IsSuccess)
            {
                this.OnTabOpened?.Invoke();
            }
        }

        /// <summary>
        /// Navigates to the already open tab and triggers <see cref="OnTabOpened"/>
        /// </summary>
        private void GoToOpenTab()
        {
            if (this.ViewModel.NavigateToOpenTab() && this.OnTabOpened != null)
            {
                this.OnTabOpened.Invoke();
            }
        }
    }
}
