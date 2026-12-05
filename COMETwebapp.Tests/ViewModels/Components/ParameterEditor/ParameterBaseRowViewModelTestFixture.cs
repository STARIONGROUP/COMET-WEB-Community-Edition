// --------------------------------------------------------------------------------------------------------------------
//  <copyright file="ParameterBaseRowViewModelTestFixture.cs" company="Starion Group S.A.">
//     Copyright (c) 2023-2026 Starion Group S.A.
//
//     This file is part of CDP4-COMET WEB Community Edition
//     The CDP4-COMET WEB Community Edition is the Starion Web Application implementation of ECSS-E-TM-10-25 Annex A and Annex C.
//
//     The CDP4-COMET WEB Community Edition is free software; you can redistribute it and/or
//     modify it under the terms of the GNU Affero General Public
//     License as published by the Free Software Foundation; either
//     version 3 of the License, or (at your option) any later version.
//
//     The CDP4-COMET WEB Community Edition is distributed in the hope that it will be useful,
//     but WITHOUT ANY WARRANTY; without even the implied warranty of
//     MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the GNU
//    Affero General Public License for more details.
//
//    You should have received a copy of the GNU Affero General Public License
//    along with this program.  If not, see <http://www.gnu.org/licenses/>.
//  </copyright>
//  --------------------------------------------------------------------------------------------------------------------

namespace COMETwebapp.Tests.ViewModels.Components.ParameterEditor
{
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Dal;

    using COMETwebapp.ViewModels.Components.ParameterEditor;

    using NUnit.Framework;

    [TestFixture]
    public class ParameterBaseRowViewModelTestFixture
    {
        private CDPMessageBus messageBus;

        [SetUp]
        public void Setup()
        {
            this.messageBus = new CDPMessageBus();
        }

        [TearDown]
        public void Teardown()
        {
            this.messageBus.ClearSubscriptions();
        }

        [Test]
        public void VerifyThatEnumerationPublishedValueShowsNames()
        {
            var enumerationParameterType = new EnumerationParameterType()
            {
                Name = "enum",
                AllowMultiSelect = true,
                ValueDefinition =
                {
                    new EnumerationValueDefinition() { Name = "enumName1", ShortName = "enumShortName1" },
                    new EnumerationValueDefinition() { Name = "enumName2", ShortName = "enumShortName2" }
                }
            };

            var parameter = new Parameter()
            {
                ParameterType = enumerationParameterType,
                ValueSet =
                {
                    new ParameterValueSet()
                    {
                        Published = new ValueArray<string>(new[] { "enumShortName1 | enumShortName2" }),
                        Computed = new ValueArray<string>(new[] { "-" })
                    }
                }
            };

            var elementDefinition = new ElementDefinition();
            elementDefinition.Parameter.Add(parameter);

            var row = new ParameterBaseRowViewModel(null, true, parameter, parameter.ValueSet[0], this.messageBus);
            Assert.That(row.PublishedValue, Is.EqualTo("enumName1, enumName2"));

            parameter.ValueSet[0].Published = new ValueArray<string>(new[] { "-" });
            row = new ParameterBaseRowViewModel(null, true, parameter, parameter.ValueSet[0], this.messageBus);
            Assert.That(row.PublishedValue, Is.EqualTo("-"));
        }
    }
}
