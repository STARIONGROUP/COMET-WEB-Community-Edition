// --------------------------------------------------------------------------------------------------------------------
//  <copyright file="ElementDefinitionTreeTestFixture.cs" company="Starion Group S.A.">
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

namespace COMETwebapp.Tests.Components.ModelEditor
{
    using Bunit;
    using Bunit.Rendering;

    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;

    using COMET.Web.Common.Model;
    using COMET.Web.Common.Model.Configuration;
    using COMET.Web.Common.Services.ConfigurationService;
    using COMET.Web.Common.Services.SessionManagement;
    using COMET.Web.Common.Test.Helpers;

    using COMETwebapp.Components.ModelEditor;
    using COMETwebapp.ViewModels.Components.ModelEditor;
    using COMETwebapp.ViewModels.Components.ModelEditor.Rows;

    using DevExpress.Blazor;

    using Microsoft.Extensions.DependencyInjection;

    using Moq;

    using NUnit.Framework;


    [TestFixture]
    public class ElementDefinitionTreeTestFixture
    {
        private BunitContext context;
        private IRenderedComponent<ElementDefinitionTree> renderedComponent;
        private ElementDefinitionTree tree;
        private Mock<IElementDefinitionTreeViewModel> elementDefinitionTreeViewModel;

        [SetUp]
        public void SetUp()
        {
            context = new BunitContext();
            context.ConfigureDevExpressBlazor();

            var configuration = new Mock<IConfigurationService>();
            configuration.Setup(x => x.ServerConfiguration).Returns(new ServerConfiguration());
            var elementDefinition = new ElementDefinition();

            var row = new ElementDefinitionTreeRowViewModel
            {
                ElementName = "Test1",
                ElementBase = elementDefinition,
                OwnerShortName = "Owner",
                IsTopElement = true
            };

            elementDefinitionTreeViewModel = new Mock<IElementDefinitionTreeViewModel>();
            elementDefinitionTreeViewModel.Setup(x => x.Rows).Returns([row]);

            context.Services.AddSingleton(configuration.Object);
            context.Services.AddSingleton(elementDefinitionTreeViewModel.Object);
            context.Services.AddSingleton<ISessionService, SessionService>();

            renderedComponent = context.Render<ElementDefinitionTree>();
            tree = renderedComponent.Instance;
        }

        [TearDown]
        public void TearDown()
        {
            context.CleanContext();
        }

        [Test]
        public void VerifyComponent()
        {
            Assert.Multiple(() =>
            {
                Assert.That(renderedComponent, Is.Not.Null);
                Assert.That(tree, Is.Not.Null);
                Assert.That(tree.ViewModel, Is.Not.Null);
            });
        }

        [Test]
        public void VerifyElementSelection()
        {
            ElementBaseTreeRowViewModel selectedModel = null;

            renderedComponent = context.Render<ElementDefinitionTree>(parameters =>
            {
                parameters
                    .Add(p => p.SelectionChanged, model => selectedModel = model);
            });

            var treeView = renderedComponent.FindComponent<DxTreeView>();

            Assert.Multiple(() =>
            {
                Assert.That(treeView.Instance.GetSelectedNodeInfo(), Is.Null);
                Assert.That(selectedModel, Is.Null);
            });

            var firstSourceRow = treeView.Find("[data-testid=element-node]");
            firstSourceRow.Click();

            Assert.Multiple(() =>
            {
                Assert.That(treeView.Instance.GetSelectedNodeInfo(), Is.Not.Null);
                Assert.That(selectedModel, Is.Not.Null);
            });
        }

        [Test]
        public void VerifyIsModelSelectionEnabled()
        {
            Assert.That(() => renderedComponent.FindComponent<DxComboBox<IterationData, IterationData>>(), Throws.TypeOf<ComponentNotFoundException>());

            renderedComponent = context.Render<ElementDefinitionTree>(parameters =>
            {
                parameters
                    .Add(p => p.IsModelSelectionEnabled, true);
            });

            Assert.That(renderedComponent.FindComponent<DxComboBox<IterationData, IterationData>>(), Is.Not.Null);
        }

        [Test]
        public void VerifyInitialIteration()
        {
            var iteration = new Iteration
            {
                Iid = Guid.NewGuid(),
                IterationSetup = new IterationSetup
                {
                    IterationNumber = 1,
                    Container = new EngineeringModelSetup
                    {
                        Iid = Guid.NewGuid(),
                        Name = "ModelName",
                        ShortName = "ModelShortName"
                    }
                }
            };

            elementDefinitionTreeViewModel.VerifySet(x => x.Iteration = iteration, Times.Never);

            renderedComponent = context.Render<ElementDefinitionTree>(parameters =>
            {
                parameters
                    .Add(p => p.InitialIteration, iteration);
            });

            elementDefinitionTreeViewModel.VerifySet(x => x.Iteration = iteration, Times.Once);
        }

        [Test]
        public void VerifyInitialIterationChangeFromViewModel()
        {
            var iteration1 = new Iteration
            {
                Iid = Guid.NewGuid(),
                IterationSetup = new IterationSetup
                {
                    IterationNumber = 1,
                    Container = new EngineeringModelSetup
                    {
                        Iid = Guid.NewGuid(),
                        Name = "ModelName",
                        ShortName = "ModelShortName"
                    }
                }
            };

            var iteration2 = new Iteration
            {
                Iid = Guid.NewGuid(),
                IterationSetup = new IterationSetup
                {
                    IterationNumber = 2,
                    Container = iteration1.IterationSetup.Container
                }
            };

            elementDefinitionTreeViewModel.VerifySet(x => x.Iteration = iteration1, Times.Never);

            renderedComponent = context.Render<ElementDefinitionTree>(parameters =>
            {
                parameters
                    .Add(p => p.InitialIteration, iteration1);
            });

            elementDefinitionTreeViewModel.VerifySet(x => x.Iteration = iteration1, Times.Once);
            elementDefinitionTreeViewModel.Setup(x => x.Iteration).Returns(iteration2);

            renderedComponent.Render();

            Assert.That(renderedComponent.Instance.InitialIteration, Is.EqualTo(iteration2));
        }

        /// <summary>
        /// Verifies that the owner and the category pills can each be toggled off on the tree nodes, the way the product tree
        /// of the System Representation allows it
        /// </summary>
        [Test]
        public void VerifyOwnerAndCategoryPillsCanBeToggled()
        {
            // The pills are shown by default.
            Assert.That(renderedComponent.FindAll(".starion-pill"), Is.Not.Empty);

            renderedComponent = context.Render<ElementDefinitionTree>(parameters =>
            {
                parameters
                    .Add(p => p.ShowOwner, false)
                    .Add(p => p.ShowCategories, false);
            });

            Assert.That(renderedComponent.FindAll(".starion-pill"), Is.Empty, "Unchecking both options must hide every pill.");
        }

        /// <summary>
        /// Verifies that unchecking <see cref="ElementDefinitionTree.ShowName" /> renders the node's short
        /// name instead of the <see cref="CardField" />-driven full name.
        /// </summary>
        [Test]
        public void VerifyShowNameFalseRendersShortName()
        {
            renderedComponent = context.Render<ElementDefinitionTree>(parameters =>
            {
                parameters
                    .Add(p => p.ShowName, false);
            });

            var firstItem = renderedComponent.Find("[data-testid=element-node]");

            Assert.That(firstItem.TextContent, Does.Not.Contain("Test1"),
                "With ShowName off, the node must fall back to the ElementBase ShortName instead of the row's full name.");
        }

        /// <summary>
        /// Verifies that <see cref="ElementDefinitionTree.ShowOnlyOwned" /> hides the definitions and usages owned by another
        /// domain, keeps a definition holding an owned usage, and still applies the search term on top of it
        /// </summary>
        [Test]
        public void VerifyShowOnlyOwned()
        {
            var ownDomain = new DomainOfExpertise { Iid = Guid.NewGuid(), Name = "System", ShortName = "SYS" };
            var otherDomain = new DomainOfExpertise { Iid = Guid.NewGuid(), Name = "Aerodynamics", ShortName = "AER" };
            var ownedDefinition = new ElementDefinition { Iid = Guid.NewGuid(), Name = "OwnedDefinition", ShortName = "OD", Owner = ownDomain };
            var otherDefinition = new ElementDefinition { Iid = Guid.NewGuid(), Name = "OtherDefinition", ShortName = "XD", Owner = otherDomain };
            var parentDefinition = new ElementDefinition { Iid = Guid.NewGuid(), Name = "ParentDefinition", ShortName = "PD", Owner = otherDomain };
            parentDefinition.ContainedElement.Add(new ElementUsage { Iid = Guid.NewGuid(), Name = "OwnedUsage", ShortName = "OU", Owner = ownDomain, ElementDefinition = ownedDefinition });
            parentDefinition.ContainedElement.Add(new ElementUsage { Iid = Guid.NewGuid(), Name = "OtherUsage", ShortName = "XU", Owner = otherDomain, ElementDefinition = otherDefinition });
            _ = new Iteration { Iid = Guid.NewGuid(), Element = { parentDefinition, ownedDefinition, otherDefinition } };

            elementDefinitionTreeViewModel.Setup(x => x.Rows).Returns([new ElementDefinitionTreeRowViewModel(parentDefinition), new ElementDefinitionTreeRowViewModel(ownedDefinition), new ElementDefinitionTreeRowViewModel(otherDefinition)]);
            elementDefinitionTreeViewModel.Setup(x => x.CurrentDomain).Returns(ownDomain);

            // the search highlight splits a node name over several elements, so the text content of the nodes is compared
            string NodeTexts() => string.Join("|", renderedComponent.FindAll("[data-testid=element-node]").Select(x => x.TextContent));

            renderedComponent = context.Render<ElementDefinitionTree>(parameters => parameters.Add(p => p.ShowOnlyOwned, true));
            renderedComponent.InvokeAsync(() => renderedComponent.FindComponent<DxTreeView>().Instance.ExpandAll());

            Assert.Multiple(() =>
            {
                Assert.That(NodeTexts(), Does.Contain("OwnedDefinition"), "an owned definition is shown");
                Assert.That(NodeTexts(), Does.Contain("OwnedUsage"), "an owned usage is shown");
                Assert.That(NodeTexts(), Does.Contain("ParentDefinition"), "the definition holding an owned usage is kept");
                Assert.That(NodeTexts(), Does.Not.Contain("OtherDefinition"), "a definition owned by another domain is hidden");
                Assert.That(NodeTexts(), Does.Not.Contain("OtherUsage"), "a usage owned by another domain is hidden");
            });

            renderedComponent.Instance.SearchTerm = "Usage";
            renderedComponent.Render();
            renderedComponent.InvokeAsync(() => renderedComponent.FindComponent<DxTreeView>().Instance.ExpandAll());

            Assert.Multiple(() =>
            {
                Assert.That(NodeTexts(), Does.Contain("OwnedUsage"), "an owned usage matching the search is shown");
                Assert.That(NodeTexts(), Does.Not.Contain("OwnedDefinition"), "an owned definition not matching the search is hidden");
                Assert.That(NodeTexts(), Does.Not.Contain("OtherUsage"), "a usage matching the search but owned by another domain is hidden");
            });

            renderedComponent = context.Render<ElementDefinitionTree>();
            renderedComponent.InvokeAsync(() => renderedComponent.FindComponent<DxTreeView>().Instance.ExpandAll());

            Assert.Multiple(() =>
            {
                Assert.That(NodeTexts(), Does.Contain("OtherDefinition"), "without the filter every definition is shown");
                Assert.That(NodeTexts(), Does.Contain("OtherUsage"), "without the filter every usage is shown");
            });

            renderedComponent.Instance.SearchTerm = "Usage";
            renderedComponent.Render();
            renderedComponent.Render(parameters => parameters.Add(p => p.ShowOnlyOwned, true));
            renderedComponent.InvokeAsync(() => renderedComponent.FindComponent<DxTreeView>().Instance.ExpandAll());

            Assert.Multiple(() =>
            {
                Assert.That(NodeTexts(), Does.Contain("OwnedUsage"), "switching the filter on while searching keeps the owned match");
                Assert.That(NodeTexts(), Does.Not.Contain("OtherUsage"), "switching the filter on while searching hides the match of another domain");
            });

            elementDefinitionTreeViewModel.Setup(x => x.CurrentDomain).Returns(otherDomain);
            renderedComponent.Render();
            renderedComponent.InvokeAsync(() => renderedComponent.FindComponent<DxTreeView>().Instance.ExpandAll());

            Assert.Multiple(() =>
            {
                Assert.That(NodeTexts(), Does.Contain("OtherUsage"), "after a domain switch the elements of the new domain are owned");
                Assert.That(NodeTexts(), Does.Not.Contain("OwnedUsage"), "after a domain switch the elements of the previous domain are hidden");
            });
        }

        [Test]
        public void VerifyDragIsNotAllowed()
        {
            var firstItem = renderedComponent.Find("[data-testid=element-node]");

            Assert.Multiple(() =>
            {
                Assert.That(firstItem, Is.Not.Null);
                Assert.That(firstItem.InnerHtml, Contains.Substring("Test1"));
                Assert.That(firstItem.Attributes.Length, Is.EqualTo(3));
            });
        }

        [Test]
        public void VerifyDragIsAllowed()
        {
            renderedComponent = context.Render<ElementDefinitionTree>(parameters =>
            {
                parameters
                    .Add(p => p.AllowDrag, true);
            });

            var firstItem = renderedComponent.Find("[data-testid=element-node]");

            Assert.Multiple(() =>
            {
                Assert.That(firstItem, Is.Not.Null);
                Assert.That(firstItem.InnerHtml, Contains.Substring("Test1"));
                Assert.That(firstItem.Attributes.Length, Is.EqualTo(11));
            });
        }
    }
}
