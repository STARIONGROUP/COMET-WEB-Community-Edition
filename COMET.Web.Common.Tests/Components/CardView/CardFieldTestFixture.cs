// --------------------------------------------------------------------------------------------------------------------
//  <copyright file="CardFieldTestFixture.cs" company="Starion Group S.A.">
//    Copyright (c) 2023-2026 Starion Group S.A.
//
//    This file is part of CDP4-COMET WEB Community Edition
//    The CDP4-COMET WEB Community Edition is the Starion Web Application implementation of ECSS-E-TM-10-25
//    Annex A and Annex C.
//
//    Licensed under the Apache License, Version 2.0 (the "License");
//    you may not use this file except in compliance with the License.
//    You may obtain a copy of the License at
//
//        http://www.apache.org/licenses/LICENSE-2.0
//
//    Unless required by applicable law or agreed to in writing, software
//    distributed under the License is distributed on an "AS IS" BASIS,
//    WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
//    See the License for the specific language governing permissions and
//    limitations under the License.
//
//  </copyright>
//  --------------------------------------------------------------------------------------------------------------------

namespace COMET.Web.Common.Tests.Components.CardView
{
    using Bunit;

    using COMET.Web.Common.Components.CardView;
    using COMET.Web.Common.Test.Helpers;

    using NUnit.Framework;

    /// <summary>
    /// Test fixture for <see cref="CardField{T}" />.
    /// </summary>
    [TestFixture]
    public class CardFieldTestFixture
    {
        /// <summary>
        /// The bunit context.
        /// </summary>
        private BunitContext context;

        /// <summary>
        /// Set up the test run.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            this.context = new BunitContext();
        }

        /// <summary>
        /// Tears down the test run.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            this.context.CleanContext();
        }

        /// <summary>
        /// Renders a <see cref="CardField{T}" /> for a plain string under the given cascaded search term.
        /// </summary>
        /// <param name="text">The text to render.</param>
        /// <param name="searchTerm">The cascaded search term.</param>
        /// <returns>The rendered <see cref="CardField{T}" />.</returns>
        private IRenderedComponent<CardField<string>> Render(string text, string searchTerm)
        {
            return this.context.Render<CardField<string>>(parameters => parameters
                .Add(p => p.Context, text)
                .AddCascadingValue("SearchTerm", searchTerm));
        }

        /// <summary>
        /// Verifies that a <see cref="CardField{T}" /> marks every case-insensitive match of the search term, treats the
        /// term literally (regex metacharacters typed in a search box must not throw) and renders a null value as nothing.
        /// </summary>
        [Test]
        public void VerifyBuildRenderTree()
        {
            var plain = this.Render("Battery pack", "PACK");
            var marks = plain.FindAll("span.search-mark");

            Assert.Multiple(() =>
            {
                Assert.That(marks, Has.Count.EqualTo(1));
                Assert.That(marks[0].TextContent, Is.EqualTo("pack"));
                Assert.That(plain.Markup, Does.Contain("Battery "));
            });

            IRenderedComponent<CardField<string>> metacharacters = null;
            Assert.That(() => metacharacters = this.Render("Mass (kg) per unit", "(kg"), Throws.Nothing);
            Assert.That(metacharacters.Find("span.search-mark").TextContent, Is.EqualTo("(kg"));

            var quantifier = this.Render("x a+b", "a+").FindAll("span.search-mark");
            Assert.That(string.Join("|", quantifier.Select(mark => mark.TextContent)), Is.EqualTo("a+"), "a '+' in the term must match the literal plus");

            IRenderedComponent<CardField<string>> empty = null;
            Assert.That(() => empty = this.Render(null, "pack"), Throws.Nothing);
            Assert.That(empty.Markup, Is.Empty);

            IRenderedComponent<CardField<NamedItem>> nullField = null;

            Assert.That(() => nullField = this.context.Render<CardField<NamedItem>>(parameters => parameters
                .Add(p => p.Context, new NamedItem())
                .Add(p => p.FieldName, nameof(NamedItem.Name))
                .AddCascadingValue("SearchTerm", "pack")), Throws.Nothing);

            Assert.That(nullField.Markup, Is.Empty);

            Assert.That(this.Render("Battery pack", " ").FindAll("span.search-mark"), Is.Empty);
        }

        /// <summary>
        /// A test type whose <see cref="Name" /> is read through a <see cref="CardField{T}.FieldName" />.
        /// </summary>
        public class NamedItem
        {
            /// <summary>
            /// Gets or sets the name, left <c>null</c> by the test.
            /// </summary>
            public string Name { get; set; }
        }
    }
}
