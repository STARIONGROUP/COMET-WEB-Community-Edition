// --------------------------------------------------------------------------------------------------------------------
// <copyright file="ViewerNodeTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2023-2026 Starion Group S.A.
//
//    This file is part of CDP4-COMET WEB Community Edition
//    The CDP4-COMET WEB Community Edition is the Starion Web Application implementation of ECSS-E-TM-10-25 Annex A and Annex C.
//
//    The CDP4-COMET WEB Community Edition is free software; you can redistribute it and/or
//    modify it under the terms of the GNU Affero General Public
//    License as published by the Free Software Foundation; either
//    version 3 of the License, or (at your option) any later version.
//
//    The CDP4-COMET WEB Community Edition is distributed in the hope that it will be useful,
//    but WITHOUT ANY WARRANTY; without even the implied warranty of
//    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU
//    Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program.  If not, see <http://www.gnu.org/licenses/>.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace COMETwebapp.Tests.Components.Viewer.Canvas
{
    using Bunit;

    using COMET.Web.Common.Test.Helpers;

    using COMETwebapp.Components.Viewer;
    using COMETwebapp.Model;
    using COMETwebapp.ViewModels.Components.Shared;
    using COMETwebapp.ViewModels.Components.Viewer;

    using Microsoft.AspNetCore.Components.Web.Virtualization;

    using Moq;

    using NUnit.Framework;


    [TestFixture]
    public class ViewerNodeTestFixture
    {
        private BunitContext context;
        private ViewerNode nodeComponent;
        private ViewerNodeViewModel componentViewModel;
        private IRenderedComponent<ViewerNode> renderedComponent;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
            this.context.ConfigureDevExpressBlazor();

            this.componentViewModel = new ViewerNodeViewModel(null);
            
            this.renderedComponent = this.context.Render<ViewerNode>(parameters 
                => parameters.Add(p=> p.ViewModel, this.componentViewModel)
                             .Add(p=>p.Level, 1)
            );
            
            this.nodeComponent = this.renderedComponent.Instance;
        }

        [TearDown]
        public void TearDown()
        {
            this.context.CleanContext();
        }

        [Test]
        public void VerifyComponent()
        {
            Assert.Multiple(() =>
            {
                Assert.That(this.nodeComponent.ViewModel, Is.Not.Null);
                Assert.That(this.nodeComponent.Level, Is.EqualTo(1));
            });
        }

        [Test]
        public void VerifyHiddenChildrenAreNotVirtualized()
        {
            var drawnChild = new ViewerNodeViewModel(new SceneObject(null));
            var hiddenChild = new ViewerNodeViewModel(new SceneObject(null)) { IsDrawn = false };
            var hiddenParentOfDrawnChild = new ViewerNodeViewModel(new SceneObject(null)) { IsDrawn = false };
            hiddenParentOfDrawnChild.AddChild(new ViewerNodeViewModel(new SceneObject(null)));
            this.componentViewModel.AddChild(drawnChild);
            this.componentViewModel.AddChild(hiddenChild);
            this.componentViewModel.AddChild(hiddenParentOfDrawnChild);
            this.componentViewModel.IsExpanded = true;

            this.renderedComponent.Render();

            Assert.That(this.renderedComponent.FindComponent<Virtualize<ViewerNodeViewModel>>().Instance.Items, Is.EqualTo(new[] { drawnChild, hiddenParentOfDrawnChild }),
                "a node rendering nothing is not virtualized, since zero-height items resize the spacers without end; a hidden node holding a drawn one still renders it");
        }
    }
}
