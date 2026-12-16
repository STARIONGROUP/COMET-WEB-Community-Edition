// --------------------------------------------------------------------------------------------------------------------
//  <copyright file="SystemNodeTestFixture.cs" company="Starion Group S.A.">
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
    using Bunit;

    using CDP4Common.EngineeringModelData;

    using COMET.Web.Common.Services.SessionManagement;
    using COMET.Web.Common.Test.Helpers;

    using COMETwebapp.Components.SystemRepresentation;
    using COMETwebapp.ViewModels.Components.SystemRepresentation;

    using Microsoft.AspNetCore.Components.Web.Virtualization;
    using Microsoft.Extensions.DependencyInjection;

    using Moq;

    using NUnit.Framework;

    /// <summary>
    /// Unit tests for the <see cref="SystemNode" /> component.
    /// </summary>
    [TestFixture]
    public class SystemNodeTestFixture
    {
        private BunitContext context;

        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
            this.context.ConfigureDevExpressBlazor();
            this.context.Services.AddSingleton(new Mock<ISessionService>().Object);
        }

        [TearDown]
        public void TearDown()
        {
            this.context.CleanContext();
        }

        /// <summary>
        /// Verifies that a hidden child is not handed to the <see cref="Virtualize{TItem}" /> of its parent: a hidden node renders
        /// nothing, and zero-height items make the virtualization resize its spacers without end, which flickers the tree.
        /// </summary>
        [Test]
        public void VerifyHiddenChildrenAreNotVirtualized()
        {
            var parent = new SystemNodeViewModel(new ElementDefinition { Iid = Guid.NewGuid(), Name = "Parent", ShortName = "P" }) { IsExpanded = true };
            var definition = new ElementDefinition { Iid = Guid.NewGuid(), Name = "Child", ShortName = "C" };
            var drawnChild = new SystemNodeViewModel(new ElementUsage { Iid = Guid.NewGuid(), Name = "Drawn", ShortName = "D", ElementDefinition = definition });
            var hiddenChild = new SystemNodeViewModel(new ElementUsage { Iid = Guid.NewGuid(), Name = "Hidden", ShortName = "H", ElementDefinition = definition }) { IsDrawn = false };
            parent.AddChild(drawnChild);
            parent.AddChild(hiddenChild);

            var renderedComponent = this.context.Render<SystemNode>(parameters => parameters.Add(p => p.ViewModel, parent));

            Assert.That(renderedComponent.FindComponent<Virtualize<SystemNodeViewModel>>().Instance.Items, Is.EqualTo(new[] { drawnChild }));
        }
    }
}
