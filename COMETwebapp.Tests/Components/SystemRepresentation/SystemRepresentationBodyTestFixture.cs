// --------------------------------------------------------------------------------------------------------------------
//  <copyright file="SystemRepresentationBodyTestFixture.cs" company="Starion Group S.A.">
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

namespace COMETwebapp.Tests.Components.SystemRepresentation
{
    using System.Collections.Concurrent;

    using Bunit;

    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Dal;
    using CDP4Dal.DAL;
    using CDP4Dal.Events;

    using DynamicData;

    using CDP4Web.Enumerations;

    using COMET.Web.Common.Components;
    using COMET.Web.Common.Components.Selectors;
    using COMET.Web.Common.Model.Configuration;
    using COMET.Web.Common.Services.ConfigurationService;
    using COMET.Web.Common.Services.SessionManagement;
    using COMET.Web.Common.Test.Helpers;

    using COMETwebapp.Components.Common;
    using COMETwebapp.Components.SystemRepresentation;
    using COMETwebapp.Utilities;
    using COMETwebapp.ViewModels.Components.Common;
    using COMETwebapp.ViewModels.Components.SystemRepresentation;

    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    using Moq;

    using NUnit.Framework;


    [TestFixture]
    public class SystemRepresentationPageTestFixture
    {
        private BunitContext context;
        private SystemRepresentationBodyViewModel viewModel;
        private Mock<ISession> session;
        private Mock<ISessionService> sessionService;
        private Assembler assembler;
        private Participant participant;
        private Person person;
        private readonly Uri uri = new("http://test.com");
        private ModelReferenceDataLibrary referenceDataLibrary;
        private EngineeringModelSetup engineeringSetup;
        private DomainOfExpertise domain;
        private Iteration iteration;
        private ConcurrentDictionary<Iteration, Tuple<DomainOfExpertise, Participant>> openIteration;
        private SiteDirectory siteDirectory;
        private CDPMessageBus messageBus;
        private SourceList<Iteration> openIterations;

        [SetUp]
        public void SetUp()
        {
            var logger = new Mock<ILogger<SessionService>>();

            this.context = new BunitContext();
            this.session = new Mock<ISession>();
            this.messageBus = new CDPMessageBus();

            this.sessionService = new Mock<ISessionService>();
            this.openIterations = new SourceList<Iteration>();
            this.sessionService.Setup(x => x.OpenIterations).Returns(this.openIterations);
            this.sessionService.Setup(x => x.Session).Returns(this.session.Object);

            this.context.Services.AddSingleton(this.sessionService.Object);
            this.context.ConfigureDevExpressBlazor();
            this.context.Services.AddAntDesign();
            this.context.Services.AddSingleton<ISelectionMediator, SelectionMediator>();
            var configuration = new Mock<IConfigurationService>();
            configuration.Setup(x => x.ServerConfiguration).Returns(new ServerConfiguration());
            this.context.Services.AddSingleton(configuration.Object);

            this.assembler = new Assembler(this.uri, this.messageBus);
            this.domain = new DomainOfExpertise(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.person = new Person(Guid.NewGuid(), this.assembler.Cache, this.uri);

            this.participant = new Participant(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Person = this.person
            };

            this.referenceDataLibrary = new ModelReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ShortName = "ARDL"
            };

            this.engineeringSetup = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Name = "TestModel",
                RequiredRdl =
                {
                    this.referenceDataLibrary
                },
                Participant = { this.participant }
            };

            var enumerationValues = new List<string> { "cube", "sphere", "cylinder" };

            var elementDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Name = "TestElement",
                Owner = this.domain,
                ShortName = "TE",
                ContainedElement =
                {
                    new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
                    {
                        Owner = this.domain,
                        ShortName = "TEU",
                        ElementDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri)
                        {
                            Name = "TestElementUsage",
                            Owner = this.domain,
                            ShortName = "TEU"
                        }
                    }
                },
                Parameter =
                {
                    new Parameter(Guid.NewGuid(), this.assembler.Cache, this.uri)
                    {
                        Owner = this.domain,
                        ParameterType = new BooleanParameterType(Guid.NewGuid(), this.assembler.Cache, this.uri)
                        {
                            Name = "paramType1",
                            ShortName = "BPT"
                        },
                        ValueSet =
                        {
                            new ParameterValueSet
                            {
                                Published = new ValueArray<string>(enumerationValues),
                                Manual = new ValueArray<string>(enumerationValues)
                            }
                        },
                        Scale = new OrdinalScale
                        {
                            Iid = Guid.NewGuid(),
                            ShortName = "m"
                        }
                    }
                }
            };

            this.iteration = new Iteration(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Container = new EngineeringModel(Guid.NewGuid(), this.assembler.Cache, this.uri)
                {
                    EngineeringModelSetup = new EngineeringModelSetup(Guid.NewGuid(), this.assembler.Cache, this.uri)
                    {
                        RequiredRdl =
                        {
                            new ModelReferenceDataLibrary(Guid.NewGuid(), this.assembler.Cache, this.uri)
                            {
                                FileType =
                                {
                                    new FileType(Guid.NewGuid(), this.assembler.Cache, this.uri) { Extension = "tar" },
                                    new FileType(Guid.NewGuid(), this.assembler.Cache, this.uri) { Extension = "gz" },
                                    new FileType(Guid.NewGuid(), this.assembler.Cache, this.uri) { Extension = "zip" }
                                }
                            }
                        },
                        Participant = { this.participant }
                    }
                },
                IterationSetup = new IterationSetup(Guid.NewGuid(), this.assembler.Cache, this.uri)
                {
                    Container = this.engineeringSetup
                },
                DomainFileStore =
                {
                    new DomainFileStore(Guid.NewGuid(), this.assembler.Cache, this.uri) { Owner = this.domain }
                },
                Option =
                {
                    new Option(Guid.NewGuid(), this.assembler.Cache, this.uri)
                    {
                        Name = "TestOption",
                        ShortName = "TO"
                    }
                }
            };

            this.openIterations.Add(this.iteration);

            elementDefinition.Category.Add(new Category(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Name = "Structure",
                ShortName = "STR"
            });

            this.iteration.Element.Add(elementDefinition);
            this.iteration.TopElement = this.iteration.Element[0];

            var option1 = new Option(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ShortName = "OPT_1",
                Name = "Option1"
            };

            this.iteration.Option.Add(option1);
            this.iteration.DefaultOption = option1;

            this.engineeringSetup.IterationSetup.Add(this.iteration.IterationSetup);

            this.openIteration = new ConcurrentDictionary<Iteration, Tuple<DomainOfExpertise, Participant>>(
                new List<KeyValuePair<Iteration, Tuple<DomainOfExpertise, Participant>>>
                {
                    new(this.iteration, new Tuple<DomainOfExpertise, Participant>(this.domain, this.participant))
                });

            this.siteDirectory = new SiteDirectory(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Model = { this.engineeringSetup }
            };

            this.siteDirectory.Person.Add(this.person);
            this.siteDirectory.Domain.Add(this.domain);

            this.session.Setup(x => x.Assembler).Returns(this.assembler);
            this.session.Setup(x => x.OpenIterations).Returns(this.openIteration);
            this.session.Setup(x => x.Credentials).Returns(new Credentials("admin", "pass", this.uri));
            this.session.Setup(x => x.RetrieveSiteDirectory()).Returns(this.siteDirectory);
            this.session.Setup(x => x.ActivePerson).Returns(this.person);

            this.sessionService.Setup(x => x.GetDomainOfExpertise(this.iteration)).Returns(this.domain);
            this.sessionService.Setup(x => x.GetSiteDirectory()).Returns(this.siteDirectory);

            var detailsPanelLogger = new Mock<ILogger<ElementDetailsPanelViewModel>>();
            var detailsPanelViewModel = new ElementDetailsPanelViewModel(this.sessionService.Object, this.messageBus, detailsPanelLogger.Object);
            var bodyLogger = new Mock<ILogger<SystemRepresentationBodyViewModel>>();
            this.viewModel = new SystemRepresentationBodyViewModel(this.sessionService.Object, this.messageBus, detailsPanelViewModel, bodyLogger.Object);
            this.context.Services.AddSingleton<ISystemRepresentationBodyViewModel>(this.viewModel);
        }

        [TearDown]
        public void TearDown()
        {
            this.context.CleanContext();
            this.viewModel.Dispose();
            this.messageBus.ClearSubscriptions();
        }

        [Test]
        public void VerifyOnInitialized()
        {
            var renderer = this.context.Render<SystemRepresentationBody>(parameters => { parameters.Add(p => p.CurrentThing, this.iteration); });

            var option1 = new Option(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                ShortName = "OPT_1",
                Name = "Option1"
            };

            var optionFilterCombo = renderer.FindComponent<OptionSelector>();

            Assert.That(optionFilterCombo, Is.Not.Null);
        }

        [Test]
        public async Task VerifySelectNode()
        {
            this.context.Render<SystemRepresentationBody>(parameters => { parameters.Add(p => p.CurrentThing, this.iteration); });

            await TaskHelper.WaitWhileAsync(() => this.viewModel.IsLoading);

            this.viewModel.Elements.Clear();
            this.viewModel.Elements.Add(this.iteration.Element[0]);

            this.viewModel.SelectElement(new SystemNodeViewModel(this.viewModel.Elements.FirstOrDefault()));

            Assert.Multiple(() =>
            {
                Assert.That(this.viewModel.DetailsPanelViewModel.ElementDefinitionDetailsViewModel.SelectedSystemNode, Is.Not.Null);
                Assert.That(this.viewModel.DetailsPanelViewModel.ElementDefinitionDetailsViewModel.Rows.Count, Is.EqualTo(1));
                Assert.That(this.viewModel.DetailsPanelViewModel.ElementDefinitionDetailsViewModel.Rows.First().ParameterTypeName, Is.EqualTo(this.iteration.Element[0].Parameter[0].ParameterType.Name));
                Assert.That(this.viewModel.DetailsPanelViewModel.ElementDefinitionDetailsViewModel.Rows.First().ShortName, Is.EqualTo(this.iteration.Element[0].Parameter[0].ParameterType.ShortName));
                Assert.That(this.viewModel.DetailsPanelViewModel.ElementDefinitionDetailsViewModel.Rows.First().Owner, Is.EqualTo(this.iteration.Element[0].Parameter[0].Owner.ShortName));
                Assert.That(this.viewModel.DetailsPanelViewModel.ElementDefinitionDetailsViewModel.Rows.First().PublishedValue, Is.Not.Null);
                Assert.That(this.viewModel.DetailsPanelViewModel.ElementDefinitionDetailsViewModel.Rows.First().ActualValue, Is.Not.Null);
                Assert.That(this.viewModel.DetailsPanelViewModel.ElementDefinitionDetailsViewModel.Rows.First().SwitchValue, Is.Not.Null);
            });
        }

        [Test]
        public async Task VerifyDetailsActionBarAndTreeNodePillsRender()
        {
            var renderer = this.context.Render<SystemRepresentationBody>(parameters => parameters.Add(p => p.CurrentThing, this.iteration));

            await TaskHelper.WaitWhileAsync(() => this.viewModel.IsLoading);

            this.viewModel.DetailsPanelViewModel.CurrentDomain = this.domain;

            // Selecting an option builds and draws the product tree, rendering SystemNode's owner and category pills.
            await renderer.InvokeAsync(() => this.viewModel.OptionSelector.SelectedOption = this.iteration.DefaultOption);

            var panel = renderer.FindComponent<ElementDetailsPanel>();

            // Selecting an ElementDefinition renders the details action bar (search box + the three add buttons).
            await renderer.InvokeAsync(() => this.viewModel.DetailsPanelViewModel.SelectElement(this.iteration.Element[0]));

            // In the app the panel re-renders from its SelectedElement subscription; force it here so the
            // SelectedElementDefinition-gated action bar is reflected in the markup.
            panel.Render();

            renderer.WaitForAssertion(() =>
            {
                Assert.That(this.viewModel.DetailsPanelViewModel.SelectedElementDefinition, Is.Not.Null, "Selecting an ElementDefinition must set SelectedElementDefinition.");
                Assert.That(() => renderer.Find("[id^='element-details-new-button']"), Throws.Nothing, "The consolidated 'New' add-actions dropdown button must render (its Parameter / Parameter Group / Element Definition items live in the DxDropDown body, which bunit does not render).");
                Assert.That(renderer.Markup, Does.Contain("STR"), "The tree node's category pill must render.");
            });

            // Toggle the tree's View display-options dropdown to cover its click handler.
            renderer.Find("[id^='systemTreeViewMenuButton']").Click();

            // Drive the details-panel search box to cover the SearchTerm binding and the owner-aware parameter filter.
            var detailsSearch = renderer.FindComponents<SearchBar>()
                .First(searchBar => searchBar.Instance.Placeholder != null && searchBar.Instance.Placeholder.Contains("parameters"));

            await renderer.InvokeAsync(() => detailsSearch.Instance.TextChanged.InvokeAsync("SYS"));

            Assert.That(detailsSearch.Instance, Is.Not.Null);

            // Simulate a drag hovering over the root node so its drop-impact badge renders. The dragged node is an
            // external usage whose container is a different ElementDefinition, so the drop is a valid move onto the
            // root (dragging one of the root's own child usages back onto the root is a no-op and not a valid drop).
            var treeViewModel = this.viewModel.ProductTreeViewModel;
            var rootNode = treeViewModel.RootViewModel;

            var externalUsage = new ElementUsage(Guid.NewGuid(), this.assembler.Cache, this.uri)
            {
                Name = "ExternalUsage",
                ShortName = "EXT",
                Owner = this.domain,
                Container = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "OtherContainer", ShortName = "OTH", Owner = this.domain },
                ElementDefinition = new ElementDefinition(Guid.NewGuid(), this.assembler.Cache, this.uri) { Name = "ExternalDefinition", ShortName = "EXTD", Owner = this.domain }
            };

            treeViewModel.DraggedNode = new SystemNodeViewModel(externalUsage);
            treeViewModel.DragOverNode = rootNode;

            var rootSystemNode = renderer.FindComponents<SystemNode>().First(node => ReferenceEquals(node.Instance.ViewModel, rootNode));
            rootSystemNode.Render();

            renderer.WaitForAssertion(() => Assert.That(renderer.Markup, Does.Contain("drop-impact-badge"), "The drop-impact badge must render on a valid drop target during a drag."));
        }

        [Test]
        public async Task VerifyTreeSearchHighlightsNodeLabelAndTags()
        {
            var renderer = this.context.Render<SystemRepresentationBody>(parameters => parameters.Add(p => p.CurrentThing, this.iteration));

            await TaskHelper.WaitWhileAsync(() => this.viewModel.IsLoading);
            await renderer.InvokeAsync(() => this.viewModel.OptionSelector.SelectedOption = this.iteration.DefaultOption);

            var tree = renderer.FindComponent<SystemRepresentationTree>();

            await renderer.InvokeAsync(() => this.viewModel.ProductTreeViewModel.SearchText = "testel");

            tree.WaitForAssertion(() => Assert.That(tree.Find(".node-text span.search-mark").TextContent, Is.EqualTo("TestEl"), "The matched part of the node label must be highlighted."));

            await renderer.InvokeAsync(() => this.viewModel.ProductTreeViewModel.SearchText = "st");

            tree.WaitForAssertion(() => Assert.That(tree.FindAll(".node-pills span.search-mark").Select(mark => mark.TextContent), Does.Contain("ST"), "The matched part of the category tag must be highlighted."));
        }

        [Test]
        public void VerifySessionRefresh()
        {
            this.viewModel.OptionSelector.SelectedOption = this.iteration.DefaultOption;
            this.viewModel.CurrentThing = this.iteration;
            this.viewModel.ProductTreeViewModel.RootViewModel.SetThing(this.iteration.Element[0]);

            Assert.Multiple(() =>
            {
                Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren(), Has.Count.EqualTo(1));
                Assert.That(this.viewModel.OptionSelector.SelectedOption, Is.EqualTo(this.iteration.DefaultOption));
            });

            this.messageBus.SendMessage(SessionServiceEvent.SessionRefreshed, this.sessionService.Object.Session);
            Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren(), Has.Count.EqualTo(1));

            var elementUsage = new ElementUsage
            {
                Iid = Guid.NewGuid(),
                Container = this.iteration.TopElement,
                ElementDefinition = this.iteration.Element[0]
            };

            this.messageBus.SendObjectChangeEvent(elementUsage, EventKind.Added);
            this.messageBus.SendMessage(SessionServiceEvent.SessionRefreshed, this.sessionService.Object.Session);
            Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren(), Has.Count.EqualTo(2));

            // Re-sending the same Added event must NOT create a duplicate node.
            this.messageBus.SendObjectChangeEvent(elementUsage, EventKind.Added);
            this.messageBus.SendMessage(SessionServiceEvent.SessionRefreshed, this.sessionService.Object.Session);
            Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren(), Has.Count.EqualTo(2), "Re-adding the same ElementUsage must not duplicate the tree node.");

            elementUsage.Name = "updatedName";
            this.messageBus.SendObjectChangeEvent(elementUsage, EventKind.Updated);
            this.messageBus.SendMessage(SessionServiceEvent.SessionRefreshed, this.sessionService.Object.Session);

            Assert.Multiple(() =>
            {
                Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren().ElementAt(1).Title, Is.EqualTo("updatedName"));
                Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren(), Has.Count.EqualTo(2));
            });

            this.messageBus.SendObjectChangeEvent(elementUsage, EventKind.Removed);
            this.messageBus.SendMessage(SessionServiceEvent.SessionRefreshed, this.sessionService.Object.Session);
            Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren(), Has.Count.EqualTo(1));

            this.messageBus.SendMessage(new DomainChangedEvent(this.iteration, this.domain));

            Assert.Multiple(() =>
            {
                Assert.That(this.viewModel.CurrentDomain, Is.EqualTo(this.domain));
                Assert.That(this.viewModel.DetailsPanelViewModel.CurrentDomain, Is.EqualTo(this.domain));
            });
        }

        [Test]
        public void VerifyUsageExcludedFromSelectedOptionIsRemovedOnRefresh()
        {
            this.viewModel.OptionSelector.SelectedOption = this.iteration.DefaultOption;
            this.viewModel.CurrentThing = this.iteration;

            Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren(), Has.Count.EqualTo(1));

            // Editing a usage to exclude it from the selected option must remove it from the tree on refresh.
            var usage = this.iteration.TopElement.ContainedElement[0];
            usage.ExcludeOption.Add(this.iteration.DefaultOption);

            this.messageBus.SendObjectChangeEvent(usage, EventKind.Updated);
            this.messageBus.SendMessage(SessionServiceEvent.SessionRefreshed, this.sessionService.Object.Session);

            Assert.That(this.viewModel.ProductTreeViewModel.RootViewModel.GetChildren(), Has.Count.EqualTo(0),
                "A usage excluded from the selected option must be removed from the product tree on refresh.");
        }
    }
}
