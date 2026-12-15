// --------------------------------------------------------------------------------------------------------------------
// <copyright file="SystemRepresentationTestFixture.cs" company="Starion Group S.A.">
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

namespace COMETwebapp.Tests.IntegrationTests
{
    using System.Threading.Tasks;

    using COMETwebapp.Tests.IntegrationTests.PageModels;

    using Microsoft.Playwright;

    using NUnit.Framework;

    using static Microsoft.Playwright.Assertions;

    /// <summary>
    /// End-to-end tests for the System Representation application, including navigating the product tree. Add further
    /// System-Representation-specific tests here (use <c>this.PageModel</c>).
    /// </summary>
    [TestFixture]
    public class SystemRepresentationTestFixture : ApplicationPageTestBase<SystemRepresentationPageModel>
    {
        /// <summary>
        /// Gets the display name of the application under test, exactly as it appears in the "View" selector.
        /// </summary>
        protected override string ApplicationName => "System Representation";

        /// <summary>
        /// Builds the page object for the application under test.
        /// </summary>
        /// <param name="page">The Playwright <see cref="IPage" />.</param>
        /// <returns>The page object.</returns>
        protected override SystemRepresentationPageModel CreatePageModel(IPage page) => new(page);

        [Test]
        public async Task VerifyCanNavigateProductTree()
        {
            await Expect(this.PageModel.TreeNodes.First).ToBeVisibleAsync();
            var initialNodeCount = await this.PageModel.TreeNodes.CountAsync();

            await this.PageModel.ExpandFirstCollapsedNodeAsync();
            await Expect(this.PageModel.TreeNodes).Not.ToHaveCountAsync(initialNodeCount);

            await this.PageModel.SelectRootNodeAsync();
            await Expect(this.PageModel.DetailsPanel.Locator("[id^='element-details-new-button']")).ToBeVisibleAsync();

            await this.PageModel.CollapseFirstExpandedNodeAsync();
            await Expect(this.PageModel.TreeNodes).ToHaveCountAsync(initialNodeCount);

            await Expect(this.Tabs.BlazorError).ToBeHiddenAsync();
        }

        /// <summary>
        /// Verifies that the "Only elements owned by … domain" switch of the View menu narrows the product tree and that
        /// switching it off shows the elements of every domain again.
        /// </summary>
        /// <returns>A <see cref="Task" />.</returns>
        [Test]
        public async Task VerifyOnlyOwnedNodesToggle()
        {
            await this.PageModel.ExpandNodesAsync(12);

            var allNodeCount = await this.PageModel.TreeNodes.CountAsync();
            var allOwners = await this.GetNodeOwnersAsync();

            Assume.That(allOwners, Has.Count.GreaterThan(1), "the seed product tree must hold elements owned by different domains");

            await this.PageModel.ViewMenuButton.ClickAsync();
            List<string> filteredOwners;

            try
            {
                await this.PageModel.OnlyOwnedNodesToggle.ClickAsync();
                await Expect(this.PageModel.TreeNodes).Not.ToHaveCountAsync(allNodeCount);

                filteredOwners = await this.GetNodeOwnersAsync();
                Assert.That(filteredOwners, Has.Count.LessThan(allOwners.Count), "the elements of other domains are hidden, apart from the ancestors of an owned one");
            }
            finally
            {
                await this.PageModel.OnlyOwnedNodesToggle.ClickAsync();
                await this.Page.Keyboard.PressAsync("Escape");
            }

            // the tree is virtualized and the filter leaves the branches it revealed expanded, so the rendered nodes are not
            // the initial ones, but an element of a domain hidden by the filter comes back
            var notFilteredOwners = string.Concat(filteredOwners.Select(owner => $":not([title=\"{owner.Replace("\\", "\\\\").Replace("\"", "\\\"")}\"])"));
            await Expect(this.PageModel.TreeNodes.Locator($".starion-pill[title^='Owning Domain Of Expertise']{notFilteredOwners}")).Not.ToHaveCountAsync(0);

            await Expect(this.Tabs.BlazorError).ToBeHiddenAsync();
        }

        /// <summary>
        /// Verifies that the product tree scrolls independently (issue #931): once the tree holds more nodes than fit
        /// on one screen, neither the shell nor the tab content area scrolls as a whole, so the tree scrolls inside its
        /// own section and the selected element's cards stay in view instead of being scrolled away.
        /// </summary>
        /// <returns>A <see cref="Task" />.</returns>
        [Test]
        public async Task VerifyTreeScrollsIndependently()
        {
            await this.PageModel.SelectRootNodeAsync();
            await this.PageModel.ExpandNodesAsync(12);

            var treeContentHeight = await ApplicationPageModel.GetContentHeightAsync(this.PageModel.TreeNodesSection);
            Assume.That(treeContentHeight, Is.GreaterThan(this.Page.ViewportSize.Height), "the seed model must hold more tree nodes than fit on one screen");

            var shellOverflow = await ApplicationPageModel.GetVerticalOverflowAsync(this.PageModel.ShellContentArea);
            var tabContentOverflow = await ApplicationPageModel.GetVerticalOverflowAsync(this.PageModel.TabContentArea);
            var treeSectionOverflow = await ApplicationPageModel.GetVerticalOverflowAsync(this.PageModel.TreeNodesSection);

            Assert.Multiple(() =>
            {
                Assert.That(shellOverflow, Is.Zero, "the page must not scroll as a whole");
                Assert.That(tabContentOverflow, Is.Zero, "the tab content area must not scroll as a whole");
                Assert.That(treeSectionOverflow, Is.GreaterThan(0), "the tree node section must be the element that scrolls");
            });

            await Expect(this.PageModel.DetailsPanel).ToBeInViewportAsync();
            await Expect(this.Tabs.BlazorError).ToBeHiddenAsync();
        }

        /// <summary>
        /// Verifies that the tree search highlights the searched text in the node labels and in the category tags
        /// and that the highlight is removed when the search is cleared.
        /// </summary>
        /// <returns>A <see cref="Task" />.</returns>
        [Test]
        public async Task VerifySearchHighlightsNodeLabelAndTags()
        {
            await Expect(this.PageModel.TreeNodes.First).ToBeVisibleAsync();

            var rootLabel = (await this.PageModel.TreeNodes.First.Locator(".node-text").InnerTextAsync()).Trim();
            Assume.That(rootLabel, Has.Length.GreaterThanOrEqualTo(3), "the seed model's root element must have a name");

            await this.PageModel.SearchAsync(rootLabel[..3]);
            await Expect(this.PageModel.LabelSearchMarks.First).ToHaveTextAsync(rootLabel[..3]);

            await this.PageModel.SearchAsync(string.Empty);
            await Expect(this.PageModel.LabelSearchMarks).ToHaveCountAsync(0);

            await this.PageModel.ExpandNodesAsync(5);
            await Expect(this.PageModel.CategoryPills.First).ToBeVisibleAsync();

            var category = (await this.PageModel.CategoryPills.First.InnerTextAsync()).Trim();

            await this.PageModel.SearchAsync(category);
            await Expect(this.PageModel.PillSearchMarks.Filter(new LocatorFilterOptions { HasText = category }).First).ToBeVisibleAsync();

            await Expect(this.Tabs.BlazorError).ToBeHiddenAsync();
        }

        /// <summary>
        /// Gets the distinct owner pill titles of the rendered nodes of the product tree.
        /// </summary>
        /// <returns>The distinct owner pill titles.</returns>
        private async Task<List<string>> GetNodeOwnersAsync()
        {
            // read in one round trip, so a re-render between reading the pills and their titles cannot interfere
            var owners = await this.PageModel.TreeNodes.Locator(".starion-pill[title^='Owning Domain Of Expertise']")
                .EvaluateAllAsync<string[]>("pills => pills.map(pill => pill.title)");

            return [.. owners.Distinct()];
        }
    }
}
