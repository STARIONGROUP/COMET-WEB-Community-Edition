// --------------------------------------------------------------------------------------------------------------------
//  <copyright file="RequirementsEditorBodyTestFixture.cs" company="Starion Group S.A.">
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

namespace COMETwebapp.Tests.Components.RequirementsEditor
{
    using Bunit;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Dal;
    using CDP4Dal.Permission;

    using DynamicData;

    using COMET.Web.Common.Model.Configuration;
    using COMET.Web.Common.Services.ConfigurationService;
    using COMET.Web.Common.Services.SessionManagement;
    using COMET.Web.Common.Test.Helpers;

    using COMETwebapp.Components.RequirementsEditor;
    using COMETwebapp.Services.Export;
    using COMETwebapp.Services.Interoperability;
    using COMETwebapp.Services.ShowHideDeprecatedThingsService;
    using COMETwebapp.ViewModels.Components.RequirementsEditor;

    using DevExpress.Blazor;

    using Microsoft.AspNetCore.Components.Web;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    using Moq;

    using NUnit.Framework;

    [TestFixture]
    public class RequirementsEditorBodyTestFixture
    {
        private static readonly string[] SectionTabs = ["Requirements", "V&V", "Changes"];

        private BunitContext context;
        private IRenderedComponent<RequirementsEditorBody> renderedComponent;
        private CDPMessageBus messageBus;
        private RequirementsEditorBodyViewModel viewModel;
        private Mock<IDomDataService> domDataService;
        private Requirement requirement;
        private Mock<ISessionService> sessionService;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
            this.context.ConfigureDevExpressBlazor();

            this.messageBus = new CDPMessageBus();

            var domain = new DomainOfExpertise { Iid = Guid.NewGuid(), ShortName = "SYS", Name = "System Engineering" };
            var category = new Category { Iid = Guid.NewGuid(), ShortName = "KUR", Name = "Key-User Requirements" };

            var group = new RequirementsGroup { Iid = Guid.NewGuid(), ShortName = "OPERATE", Name = "Operate", Owner = domain };

            this.requirement = new Requirement
            {
                Iid = Guid.NewGuid(), ShortName = "R24", Name = "Provide user with sensor information", Owner = domain,
                Definition = { new Definition { LanguageCode = "en", Content = "The USV SHALL provide sensor information." } },
                Category = { category },
                Group = group
            };

            var massParameterType = new SimpleQuantityKind { Iid = Guid.NewGuid(), ShortName = "m", Name = "mass" };
            var kilogramScale = new RatioScale { Iid = Guid.NewGuid(), ShortName = "kg", Name = "kilogram" };
            this.requirement.ParameterValue.Add(new SimpleParameterValue { Iid = Guid.NewGuid(), ParameterType = massParameterType, Scale = kilogramScale, Value = new ValueArray<string>(["100"]) });

            var relationalExpression = new RelationalExpression { Iid = Guid.NewGuid(), ParameterType = massParameterType, RelationalOperator = RelationalOperatorKind.LE, Scale = kilogramScale, Value = new ValueArray<string>(["100"]) };
            this.requirement.ParametricConstraint.Add(new ParametricConstraint { Iid = Guid.NewGuid(), Expression = { relationalExpression }, TopExpression = relationalExpression });

            var specification = new RequirementsSpecification { Iid = Guid.NewGuid(), ShortName = "KUR", Name = "Key-User Requirements", Owner = domain };
            specification.Group.Add(group);
            specification.Requirement.Add(this.requirement);

            var iteration = new Iteration { Iid = Guid.NewGuid() };
            iteration.RequirementsSpecification.Add(specification);
            iteration.Relationship.Add(new BinaryRelationship { Iid = Guid.NewGuid(), Source = this.requirement, Target = new ElementDefinition { Iid = Guid.NewGuid(), ShortName = "SAT", Name = "Satellite" } });

            var openIterations = new SourceList<Iteration>();
            openIterations.Add(iteration);
            this.sessionService = new Mock<ISessionService>();
            this.sessionService.Setup(x => x.OpenIterations).Returns(openIterations);
            var session = new Mock<ISession>();
            var permissionService = new Mock<IPermissionService>();
            permissionService.Setup(x => x.CanWrite(It.IsAny<Thing>())).Returns(true);
            session.Setup(x => x.PermissionService).Returns(permissionService.Object);
            session.Setup(x => x.OpenReferenceDataLibraries).Returns([]);
            this.sessionService.Setup(x => x.Session).Returns(session.Object);
            this.sessionService.Setup(x => x.GetDomainOfExpertise(iteration)).Returns(domain);


            var configuration = new Mock<IConfigurationService>();
            configuration.Setup(x => x.ServerConfiguration).Returns(new ServerConfiguration());

            this.viewModel = new RequirementsEditorBodyViewModel(this.sessionService.Object, this.messageBus, new ShowHideDeprecatedThingsService(), new Mock<ILogger<RequirementsEditorBodyViewModel>>().Object, new Mock<IExportService>().Object)
            {
                CurrentThing = iteration
            };

            this.domDataService = new Mock<IDomDataService>();

            this.context.Services.AddSingleton(configuration.Object);
            this.context.Services.AddSingleton(this.sessionService.Object);
            this.context.Services.AddSingleton(this.domDataService.Object);
            this.context.Services.AddSingleton<ICDPMessageBus>(this.messageBus);
            this.context.Services.AddSingleton<IRequirementsEditorBodyViewModel>(this.viewModel);
            this.context.Services.AddSingleton(new Mock<IExportService>().Object);

            this.renderedComponent = this.context.Render<RequirementsEditorBody>();
        }

        [TearDown]
        public void Teardown()
        {
            this.context.CleanContext();
            this.viewModel.Dispose();
            this.messageBus.ClearSubscriptions();
            this.messageBus.Dispose();
        }

        [Test]
        public void VerifyDocumentRenders()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            var tree = this.renderedComponent.FindComponent<RequirementsTree>();
            var document = this.renderedComponent.FindComponent<RequirementsDocument>();
            var markup = this.renderedComponent.Markup;

            Assert.Multiple(() =>
            {
                Assert.That(tree, Is.Not.Null);
                Assert.That(document, Is.Not.Null);
                Assert.That(markup, Does.Contain("R24"));
                Assert.That(markup, Does.Contain("The USV SHALL provide sensor information."));
                Assert.That(markup, Does.Contain("starion-pill"));
                Assert.That(markup, Does.Contain("KUR"));
            });
        }

        [Test]
        public void VerifyScrollTargetIsScrolledIntoViewAndCleared()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            this.renderedComponent.InvokeAsync(() => this.viewModel.ScrollTarget = this.requirement);

            this.renderedComponent.WaitForAssertion(() =>
            {
                this.domDataService.Verify(x => x.ScrollElementIntoView(RequirementsDocument.RequirementAnchorId(this.requirement)), Times.Once);
                Assert.That(this.viewModel.ScrollTarget, Is.Null, "the target is cleared once scrolled");
            });
        }

        [Test]
        public void VerifyTreeNameToggle()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            Assert.That(this.renderedComponent.Markup, Does.Contain("KUR"), "the tree labels by short name by default");

            this.renderedComponent.InvokeAsync(() => this.viewModel.TreeUsesShortName = false);

            this.renderedComponent.WaitForAssertion(() => Assert.That(this.renderedComponent.Markup, Does.Contain("Key-User Requirements"), "the tree labels by name when toggled"));
        }

        [Test]
        public void VerifyDisplayModeChangesLayout()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            Assert.That(this.renderedComponent.Markup, Does.Contain("req-row-header"), "default mode shows the name on its own header line");

            this.renderedComponent.InvokeAsync(() => this.viewModel.DisplayMode = RequirementRowDisplayMode.ShortNameAndDefinition);

            this.renderedComponent.WaitForAssertion(() => Assert.That(this.renderedComponent.Markup, Does.Not.Contain("req-row-header")));
        }

        [Test]
        public void VerifyInlineDefinitionEdit()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            this.renderedComponent.Find(".req-def-display").Click();

            Assert.That(this.renderedComponent.Markup, Does.Contain("req-def-editor"), "Clicking the definition opens the inline editor.");

            this.renderedComponent.Find(".req-def-cancel").Click();

            Assert.That(this.renderedComponent.Markup, Does.Not.Contain("req-def-editor"), "Cancel closes the inline editor without saving.");

            this.renderedComponent.Find(".req-def-display").Click();
            Assert.That(this.renderedComponent.Markup, Does.Contain("req-def-editor"));

            this.renderedComponent.Find(".req-def-editor").KeyDown(new KeyboardEventArgs { Key = "Escape" });

            Assert.That(this.renderedComponent.Markup, Does.Not.Contain("req-def-editor"), "Escape closes the inline editor without saving.");
        }

        [Test]
        public void VerifyExportButtonOpensDialog()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            this.renderedComponent.Find("#requirement-export").Click();

            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.ExportViewModel.IsVisible, Is.True));
        }

        [Test]
        public void VerifyDetailTogglesRevealSections()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            Assert.Multiple(() =>
            {
                Assert.That(this.renderedComponent.Markup, Does.Not.Contain("req-row-values"));
                Assert.That(this.renderedComponent.Markup, Does.Not.Contain("req-section"));
            });

            this.viewModel.ShowSimpleParameterValues = true;
            this.viewModel.ShowParametricConstraints = true;
            this.viewModel.ShowTraceability = true;

            var document = this.context.Render<RequirementsDocument>(parameters => parameters.Add(p => p.ViewModel, this.viewModel));

            Assert.Multiple(() =>
            {
                Assert.That(document.Markup, Does.Contain("req-row-values"), "the value columns must be on the requirement row");
                Assert.That(document.Markup, Does.Contain("req-value-display"), "the existing value must be shown and clickable");
                Assert.That(document.Markup, Does.Contain("Constraints"));
                Assert.That(document.Markup, Does.Contain("req-expr-leaf"));
                Assert.That(document.Markup, Does.Contain("Traceability"));
                Assert.That(document.Markup, Does.Contain("Satellite"), "the related element definition must be listed");
            });
        }

        [Test]
        public void VerifyActiveViewTogglesPanes()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            var panes = this.renderedComponent.FindAll("div.req-view-pane");
            var tabs = this.renderedComponent.FindComponents<DxToolbarItem>().Select(x => x.Instance.Text).ToList();

            Assert.Multiple(() =>
            {
                Assert.That(tabs, Is.EqualTo(SectionTabs), "the section tabs read Requirements, V&V, Changes");
                Assert.That(panes, Has.Count.EqualTo(2), "the V&V tab is only mounted while active");
                Assert.That(panes[0].ClassList, Does.Not.Contain("req-view-hidden"), "the document pane is visible while Document is active");
                Assert.That(panes[1].ClassList, Does.Contain("req-view-hidden"), "the changelog pane starts hidden");
                Assert.That(this.renderedComponent.FindAll(".vandv-tab"), Is.Empty);
            });

            this.renderedComponent.InvokeAsync(() => this.viewModel.ActiveView = RequirementsEditorView.Changelog);

            this.renderedComponent.WaitForAssertion(() =>
            {
                var panesAfterSwitch = this.renderedComponent.FindAll("div.req-view-pane");

                Assert.Multiple(() =>
                {
                    Assert.That(panesAfterSwitch[0].ClassList, Does.Contain("req-view-hidden"), "the document pane is hidden once Changelog is active");
                    Assert.That(panesAfterSwitch[1].ClassList, Does.Not.Contain("req-view-hidden"), "the changelog pane becomes visible");
                });
            });

            this.renderedComponent.InvokeAsync(() => this.viewModel.ActiveView = RequirementsEditorView.VandV);

            this.renderedComponent.WaitForAssertion(() =>
            {
                var panesAfterSwitch = this.renderedComponent.FindAll("div.req-view-pane");

                Assert.Multiple(() =>
                {
                    Assert.That(panesAfterSwitch, Has.Count.EqualTo(3));
                    Assert.That(panesAfterSwitch[1].ClassList, Does.Not.Contain("req-view-hidden"), "the V&V pane becomes visible");
                    Assert.That(panesAfterSwitch[1].QuerySelector(".vandv-tab"), Is.Not.Null, "the V&V pane hosts the V&V tab");
                    Assert.That(panesAfterSwitch[0].ClassList, Does.Contain("req-view-hidden"));
                    Assert.That(panesAfterSwitch[2].ClassList, Does.Contain("req-view-hidden"));
                });
            });
        }

        [Test]
        public void VerifyBackButtonShownWhenCameFromChangelog()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            Assert.That(this.renderedComponent.FindComponents<DxToolbarItem>().Any(x => x.Instance.Name == "Back"), Is.False,
                "no Back item is offered before the document was reached from the changelog");

            this.renderedComponent.InvokeAsync(() => this.viewModel.CameFromChangelog = true);

            this.renderedComponent.WaitForAssertion(() =>
                Assert.That(this.renderedComponent.FindComponents<DxToolbarItem>().Any(x => x.Instance.Name == "Back"), Is.True,
                    "a Back item is offered once the document was reached from the changelog"));
        }

        [Test]
        public void VerifyVandVSectionTabClick()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));
            this.renderedComponent.InvokeAsync(() => this.viewModel.CameFromChangelog = true);

            this.renderedComponent.FindAll(".section-tabs button").First(x => x.TextContent.Trim() == "V&V").Click();

            this.renderedComponent.WaitForAssertion(() =>
            {
                Assert.Multiple(() =>
                {
                    Assert.That(this.viewModel.ActiveView, Is.EqualTo(RequirementsEditorView.VandV));
                    Assert.That(this.viewModel.CameFromChangelog, Is.False, "leaving for the V&V tab forgets the way back to the changelog");
                    Assert.That(this.renderedComponent.FindAll(".vandv-tab"), Has.Count.EqualTo(1));
                });
            });
        }

        [Test]
        public async Task VerifyChangelogFollowsShowVandV()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));
            var changelog = this.renderedComponent.FindComponent<RequirementsChangelog>();
            var hiddenByDefault = changelog.Instance.ShowVandV;

            await this.renderedComponent.InvokeAsync(() => this.viewModel.ShowVandV = true);
            this.renderedComponent.WaitForAssertion(() => Assert.That(changelog.Instance.ShowVandV, Is.True, "the changelog follows the document toggle"));

            await this.renderedComponent.InvokeAsync(() => changelog.Instance.ShowVandVChanged.InvokeAsync(false));

            Assert.Multiple(() =>
            {
                Assert.That(hiddenByDefault, Is.False);
                Assert.That(this.viewModel.ShowVandV, Is.False, "the changelog switch drives the same toggle");
            });
        }

        [Test]
        public void VerifyShowAnnotationsTogglesTheAnnotationBadges()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            Assert.That(this.renderedComponent.FindAll(".ann-badges"), Has.Count.EqualTo(1), "the annotation badges are shown on the requirement by default");

            this.viewModel.ShowAnnotations = false;
            this.renderedComponent.Render();

            Assert.That(this.renderedComponent.FindAll(".ann-badges"), Is.Empty, "hiding the annotations removes the badges from the requirement");

            this.viewModel.ShowAnnotations = true;
            this.renderedComponent.Render();

            Assert.That(this.renderedComponent.FindAll(".ann-badges"), Has.Count.EqualTo(1), "showing them again restores the badges");
        }

        [Test]
        public void VerifyTheFilterTagBoxesHaveNoFixedId()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            // DevExpress places a tag box's drop-down under the element its id selects: a fixed id would select the other
            // panel's box when the page is open in both panels of the split view (#983)
            var filters = this.renderedComponent.FindAll("[data-testid^=requirement-][data-testid$=-filter]");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(filters.Select(x => x.GetAttribute("data-testid")),
                    Is.EquivalentTo(new[] { "requirement-owner-filter", "requirement-category-filter", "requirement-annotation-filter" }));

                Assert.That(filters.Select(x => x.Id), Has.None.StartsWith("requirement-"), "the ids are left to DevExpress, which makes them unique");
            }
        }

        [Test]
        public void VerifyAnnotationFilterAndPanelRender()
        {
            this.renderedComponent.WaitForAssertion(() => Assert.That(this.viewModel.IsLoading, Is.False));

            using (Assert.EnterMultipleScope())
            {
                Assert.That(this.renderedComponent.FindAll("[data-testid=requirement-annotation-filter]"), Has.Count.EqualTo(1), "the toolbar offers the annotation filter");
                Assert.That(this.renderedComponent.Find(".req-editor-layout").ClassList, Does.Not.Contain("annotations-open"));
                Assert.That(this.renderedComponent.FindAll("#annotations-panel"), Is.Empty);
            }

            this.renderedComponent.InvokeAsync(() => this.viewModel.AnnotationsViewModel.OpenPanel(this.requirement));

            this.renderedComponent.WaitForAssertion(() =>
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(this.renderedComponent.Find(".req-editor-layout").ClassList, Does.Contain("annotations-open"));
                    Assert.That(this.renderedComponent.FindAll("#annotations-panel"), Has.Count.EqualTo(1));
                }
            });

            this.renderedComponent.InvokeAsync(() => this.viewModel.AnnotationsViewModel.ClosePanel());

            this.renderedComponent.WaitForAssertion(() =>
            {
                using (Assert.EnterMultipleScope())
                {
                    Assert.That(this.renderedComponent.Find(".req-editor-layout").ClassList, Does.Not.Contain("annotations-open"));
                    Assert.That(this.renderedComponent.FindAll("#annotations-panel"), Is.Empty);
                }
            });
        }
    }
}
