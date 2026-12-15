// --------------------------------------------------------------------------------------------------------------------
// <copyright file="RequirementManagementPageModel.cs" company="Starion Group S.A.">
//    Copyright (c) 2023-2026 Starion Group S.A.
//
//    This file is part of COMET WEB Community Edition
//    The COMET WEB Community Edition is the Starion Group Web Application implementation of ECSS-E-TM-10-25 Annex A and Annex C.
//
//    The COMET WEB Community Edition is free software; you can redistribute it and/or
//    modify it under the terms of the GNU Affero General Public
//    License as published by the Free Software Foundation; either
//    version 3 of the License, or (at your option) any later version.
//
//    The COMET WEB Community Edition is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU
//    Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program.  If not, see <http://www.gnu.org/licenses/>.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace COMETwebapp.Tests.IntegrationTests.PageModels
{
    using System.Threading.Tasks;

    using Microsoft.Playwright;

    /// <summary>
    /// Page object for the Requirement Management application (search, owner/category filters, table of contents and
    /// the requirements document).
    /// </summary>
    public class RequirementManagementPageModel : ApplicationPageModel
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RequirementManagementPageModel" /> class.
        /// </summary>
        /// <param name="page">The Playwright <see cref="IPage" />.</param>
        public RequirementManagementPageModel(IPage page)
            : base(page)
        {
        }

        /// <summary>
        /// Gets a selector for an element that is only present once this page has rendered.
        /// </summary>
        protected override string LandmarkSelector => "#requirementmanagement-body";

        /// <summary>
        /// Gets the requirements editor body container.
        /// </summary>
        public ILocator Body => this.Page.Locator("#requirementmanagement-body");

        /// <summary>
        /// Gets the definitions search bar.
        /// </summary>
        public ILocator SearchBar => this.Page.Locator("#requirement-search");

        /// <summary>
        /// Gets the table-of-contents collapse toggle.
        /// </summary>
        public ILocator TableOfContentsToggle => this.Page.Locator("#requirement-toc-toggle");

        /// <summary>
        /// Gets the owner filter tag box.
        /// </summary>
        public ILocator OwnerFilter => this.Page.Locator("[data-testid=requirement-owner-filter]");

        /// <summary>
        /// Gets the category filter tag box.
        /// </summary>
        public ILocator CategoryFilter => this.Page.Locator("[data-testid=requirement-category-filter]");

        /// <summary>
        /// Gets the "View" layout-and-display options cog in the toolbar.
        /// </summary>
        public ILocator ViewMenuButton => this.Body.Locator("[id^='reqViewMenuButton']");

        /// <summary>
        /// Gets the "Only Requirements owned by … domain" toggle, which lives inside the <see cref="ViewMenuButton" />
        /// dropdown (open the cog before interacting with it).
        /// </summary>
        public ILocator OnlyOwnedRequirementsToggle => this.Page.Locator("[data-testid=only-owned-requirements-toggle]");

        /// <summary>
        /// Gets the requirement rows of the document viewer.
        /// </summary>
        public ILocator RequirementRows => this.Document.Locator(".req-row");

        /// <summary>
        /// Gets the specification rows in the table of contents.
        /// </summary>
        public ILocator TableOfContentsRows => this.Page.Locator(".req-tree-row");

        /// <summary>
        /// Gets the toolbar button that opens the export configuration dialog.
        /// </summary>
        public ILocator ExportButton => this.Page.Locator("#requirement-export");

        /// <summary>
        /// Gets the confirm button of the export configuration dialog.
        /// </summary>
        public ILocator ExportConfirmButton => this.Page.Locator("#requirement-export-confirm");

        /// <summary>
        /// Gets the cancel button of the export configuration dialog.
        /// </summary>
        public ILocator ExportCancelButton => this.Page.Locator("#requirement-export-cancel");

        /// <summary>
        /// Gets the specification selector of the export configuration dialog.
        /// </summary>
        public ILocator ExportSpecificationSelector => this.Page.Locator("#requirement-export-specifications");

        /// <summary>
        /// Gets the requirements document viewer.
        /// </summary>
        public ILocator Document => this.Page.Locator(".req-document");

        /// <summary>
        /// Gets the specification title shown at the top of the document viewer once a specification is opened.
        /// </summary>
        public ILocator DocumentSpecificationTitle => this.Document.Locator(".req-spec-title");

        /// <summary>
        /// Gets the toolbar filter narrowing the document to requirements carrying (open) annotations.
        /// </summary>
        public ILocator AnnotationFilter => this.Page.Locator("[data-testid=requirement-annotation-filter]");

        /// <summary>
        /// Gets the per-requirement annotation controls of the document: the kind badges of an annotated requirement,
        /// and the "annotate" button of one without annotations (only rendered when the user may annotate).
        /// </summary>
        public ILocator AnnotationTriggers => this.Document.Locator(".ann-badge, .ann-badge-add");

        /// <summary>
        /// Gets the annotations side panel, rendered only while it is open.
        /// </summary>
        public ILocator AnnotationPanel => this.Page.Locator("#annotations-panel");

        /// <summary>
        /// Gets the close button of the annotations side panel.
        /// </summary>
        public ILocator AnnotationPanelCloseButton => this.Page.Locator("#annotations-close");

        /// <summary>
        /// Gets a value indicating whether the table of contents contains at least one specification.
        /// </summary>
        /// <returns><c>true</c> if a specification row is present.</returns>
        public async Task<bool> HasSpecificationsAsync()
        {
            return await this.TableOfContentsRows.CountAsync() > 0;
        }

        /// <summary>
        /// Selects the first specification in the table of contents, which opens it in the document viewer.
        /// </summary>
        /// <returns>A <see cref="Task" />.</returns>
        public Task OpenFirstSpecificationAsync()
        {
            return this.TableOfContentsRows.First.ClickAsync();
        }

        /// <summary>
        /// Opens the export configuration dialog from the toolbar.
        /// </summary>
        /// <returns>A <see cref="Task" />.</returns>
        public Task OpenExportDialogAsync()
        {
            return this.ExportButton.ClickAsync();
        }

        /// <summary>
        /// Computes how many pixels the right edge of the requirements document sticks out past the right edge of the
        /// viewport. The owner pill and the row actions are aligned against that edge, so any positive value means they
        /// are rendered off the visible area.
        /// </summary>
        /// <returns>The number of pixels the document overshoots the viewport by; zero or less when it fits.</returns>
        public Task<double> GetDocumentRightOvershootAsync()
        {
            return this.Page.EvaluateAsync<double>(
                "() => document.querySelector('.req-document').getBoundingClientRect().right - document.documentElement.clientWidth");
        }
    }
}
