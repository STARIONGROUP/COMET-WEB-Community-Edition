// --------------------------------------------------------------------------------------------------------------------
//  <copyright file="SessionServiceTestFixture.cs" company="Starion Group S.A.">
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

namespace COMET.Web.Common.Tests.Services.SessionManagement
{
    using System;
    using System.Collections.Concurrent;
    using System.IO.Compression;

    using CDP4Common.CommonData;
    using CDP4Common.EngineeringModelData;
    using CDP4Common.SiteDirectoryData;
    using CDP4Common.Types;

    using CDP4Dal;
    using CDP4Dal.DAL;
    using CDP4Dal.Operations;

    using COMET.Web.Common.Model;
    using COMET.Web.Common.Services.NotificationService;
    using COMET.Web.Common.Services.SessionManagement;

    using DynamicData;

    using FluentResults;

    using Microsoft.Extensions.Logging;

    using Moq;

    using NUnit.Framework;

    [TestFixture]
    public class SessionServiceTestFixture
    {
        private SessionService sessionService;
        private readonly Uri uri = new("http://test.com/");
        private CDPMessageBus messageBus;
        private Mock<INotificationService> notificationService;

        [SetUp]
        public void Setup()
        {
            var logger = new Mock<ILogger<SessionService>>();
            this.messageBus = new CDPMessageBus();
            this.notificationService = new Mock<INotificationService>();
            this.notificationService.Setup(x => x.Results).Returns(new SourceList<ResultNotification>());
            this.sessionService = new SessionService(logger.Object, this.messageBus, this.notificationService.Object);

            var engineeringModel = new EngineeringModel();
            this.sessionService.OpenIterations.Add(new Iteration(){ Container = engineeringModel});
        }

        [TearDown]
        public void Teardown()
        {
            this.messageBus.ClearSubscriptions();
        }

        [Test]
        public void VerifyQueryOpenEngineeringModels()
        {
            var openEngineeringModels = this.sessionService.OpenEngineeringModels;
            Assert.That(openEngineeringModels, Has.Count.EqualTo(1));
        }

        [Test]
        public void VerifyCreateOrUpdateThings()
        {
            var siteDirectory = new SiteDirectory();
            var domain = new DomainOfExpertise();
            siteDirectory.Domain.Add(domain);

            Assert.Multiple(() =>
            {
                Assert.That(async () => await this.sessionService.CreateOrUpdateThings(siteDirectory, [domain], ["file A"]), Throws.InvalidOperationException);
                Assert.That(async () => await this.sessionService.CreateOrUpdateThingsWithNotification(siteDirectory, [domain], ["file A"]), Throws.InvalidOperationException);
                Assert.That(async () => await this.sessionService.CreateOrUpdateThingsWithNotification(siteDirectory, [domain]), Throws.InvalidOperationException);
            });
        }

        [Test]
        public void VerifyCreateUpdateAndDeleteThingsWithNotification()
        {
            var siteDirectory = new SiteDirectory();
            var domain = new DomainOfExpertise();
            var obsoleteDomain = new DomainOfExpertise { Container = siteDirectory };
            siteDirectory.Domain.Add(domain);

            Assert.Multiple(() =>
            {
                Assert.That(async () => await this.sessionService.CreateUpdateAndDeleteThingsWithNotification(siteDirectory, [domain], [obsoleteDomain]), Throws.InvalidOperationException);
                Assert.That(async () => await this.sessionService.CreateUpdateAndDeleteThingsWithNotification(siteDirectory, [], []), Throws.TypeOf<ArgumentOutOfRangeException>());
            });
        }

        [Test]
        public async Task VerifyReadEngineeringModel()
        {
            var readingResult = await this.sessionService.ReadEngineeringModels([new EngineeringModelSetup()]);
            Assert.That(readingResult.IsSuccess, Is.EqualTo(false));
        }

        [Test]
        public async Task VerifyReadIterationThatFails()
        {
            var session = CreateSessionMock(true);
            var credentials = new Credentials("user", "pass", new Uri("file:///archive.zip"));
            session.Setup(x => x.Credentials).Returns(credentials);
            session.Setup(x => x.Read(It.IsAny<Iteration>(), It.IsAny<DomainOfExpertise>(), It.IsAny<bool>())).ThrowsAsync(new FileLoadException("Could not locate the engineeringModel setup information"));
            InjectSession(this.sessionService, session.Object);

            var modelSetup = new EngineeringModelSetup { Iid = Guid.NewGuid(), EngineeringModelIid = Guid.NewGuid() };
            var iterationSetup = new IterationSetup { Iid = Guid.NewGuid(), IterationIid = Guid.NewGuid() };
            modelSetup.IterationSetup.Add(iterationSetup);
            var openBefore = this.sessionService.OpenIterations.Count;

            var result = await this.sessionService.ReadIteration(iterationSetup, new DomainOfExpertise { Iid = Guid.NewGuid() });

            Assert.Multiple(() =>
            {
                Assert.That(result.IsFailed, Is.True, "an exception here has nothing above it and ends the circuit");
                Assert.That(result.Errors[0].Message, Is.EqualTo("The iteration could not be read. See the log for details."), "no paths of the server in the message");
                Assert.That(this.sessionService.OpenIterations.Count, Is.EqualTo(openBefore));
                Mock.Get(session.Object.Dal).Verify(x => x.InitializeDalCredentials(credentials), Times.Once, "the file DAL closed itself, the next read or the logout would throw");
            });

            var writableSession = CreateSessionMock(false);
            writableSession.Setup(x => x.Read(It.IsAny<Iteration>(), It.IsAny<DomainOfExpertise>(), It.IsAny<bool>())).ThrowsAsync(new FileLoadException("broken"));
            InjectSession(this.sessionService, writableSession.Object);

            await this.sessionService.ReadIteration(iterationSetup, new DomainOfExpertise { Iid = Guid.NewGuid() });

            Mock.Get(writableSession.Object.Dal).Verify(x => x.InitializeDalCredentials(It.IsAny<Credentials>()), Times.Never, "only the file DAL closes itself");
        }

        [Test]
        public async Task VerifyWriteTransaction()
        {
            var readOnlySession = CreateSessionMock(true);
            InjectSession(this.sessionService, readOnlySession.Object);

            var readOnlyResult = await this.sessionService.WriteTransaction(new OperationContainer($"/SiteDirectory/{Guid.NewGuid()}"), []);

            var writeableSession = CreateSessionMock(false);
            InjectSession(this.sessionService, writeableSession.Object);

            var writeableResult = await this.sessionService.WriteTransaction(new OperationContainer($"/SiteDirectory/{Guid.NewGuid()}"), []);

            Assert.Multiple(() =>
            {
                Assert.That(readOnlyResult.IsFailed, Is.True);
                readOnlySession.Verify(x => x.Write(It.IsAny<OperationContainer>(), It.IsAny<IEnumerable<string>>()), Times.Never);
                Assert.That(writeableResult.IsSuccess, Is.True);
                writeableSession.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Once);
            });
        }

        [Test]
        public async Task VerifyWriteWithoutFilesPassesNoFileList()
        {
            // Any file list, even an empty one, makes the DAL post multipart/form-data, which the SiteDirectory endpoint
            // refuses with 400 "The POST message could not be deserialized" (#991)
            var session = CreateSessionMock(false);
            InjectSession(this.sessionService, session.Object);

            var results = new[]
            {
                await this.WriteNewDomain((container, domain) => this.sessionService.CreateOrUpdateThings(container, [domain])),
                await this.WriteNewDomain((container, domain) => this.sessionService.CreateOrUpdateThings(container, [domain], [])),
                await this.WriteNewDomain((container, domain) => this.sessionService.CreateOrUpdateThings(container, [domain], null)),
                await this.WriteNewDomain((container, domain) => this.sessionService.CreateOrUpdateThingsWithNotification(container, [domain])),
                await this.sessionService.WriteTransaction(new OperationContainer($"/SiteDirectory/{Guid.NewGuid()}")),
                await this.sessionService.WriteTransaction(new OperationContainer($"/SiteDirectory/{Guid.NewGuid()}"), [])
            };

            Assert.Multiple(() =>
            {
                foreach (var result in results)
                {
                    Assert.That(result.IsSuccess, Is.True);
                }

                session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Exactly(results.Length));
                session.Verify(x => x.Write(It.IsAny<OperationContainer>(), It.IsAny<IEnumerable<string>>()), Times.Never);
            });
        }

        [Test]
        public async Task VerifyWriteWithFilesPassesTheFiles()
        {
            var session = CreateSessionMock(false);
            InjectSession(this.sessionService, session.Object);

            var result = await this.WriteNewDomain((container, domain) => this.sessionService.CreateOrUpdateThings(container, [domain], ["file A"]));

            Assert.Multiple(() =>
            {
                Assert.That(result.IsSuccess, Is.True);
                session.Verify(x => x.Write(It.IsAny<OperationContainer>(), It.Is<IEnumerable<string>>(files => files.SequenceEqual(new[] { "file A" }))), Times.Once);
                session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);
            });
        }

        [Test]
        public async Task VerifyEveryWriteEntryPointIsBlockedWhenReadOnly()
        {
            var session = CreateSessionMock(true);
            InjectSession(this.sessionService, session.Object);

            var siteDirectory = new SiteDirectory();
            var domain = new DomainOfExpertise();
            siteDirectory.Domain.Add(domain);

            // The CDP4Web base class carries its own two-argument overloads that write through its own WriteTransaction,
            // so guarding only the local three-argument overload leaves these paths able to write to a read-only source.
            var results = new[]
            {
                await this.sessionService.CreateOrUpdateThings(siteDirectory.Clone(false), [domain]),
                await this.sessionService.CreateOrUpdateThings(siteDirectory.Clone(false), [domain], []),
                await this.sessionService.CreateOrUpdateThingsWithNotification(siteDirectory.Clone(false), [domain]),
                await this.sessionService.CreateOrUpdateThingsWithNotification(siteDirectory.Clone(false), [domain], []),
                await this.sessionService.WriteTransaction(new OperationContainer($"/SiteDirectory/{Guid.NewGuid()}")),
                await this.sessionService.WriteTransaction(new OperationContainer($"/SiteDirectory/{Guid.NewGuid()}"), [])
            };

            Assert.Multiple(() =>
            {
                foreach (var result in results)
                {
                    Assert.That(result.IsFailed, Is.True, "every write entry point should refuse a read-only data source");
                }

                session.Verify(x => x.Write(It.IsAny<OperationContainer>(), It.IsAny<IEnumerable<string>>()), Times.Never);
                session.Verify(x => x.Write(It.IsAny<OperationContainer>()), Times.Never);
            });
        }

        [Test]
        public async Task VerifyWriteGuardHoldsThroughEveryInterfaceReference()
        {
            // The read-only guard is implemented by hiding the CDP4Web base write methods with `new`, which only
            // redirects call sites that resolve the interface member to this class's implementation. Because this class
            // re-declares ISessionService (rather than relying solely on inheriting it), the compiler binds the write
            // methods on BOTH interfaces to the guarded overrides here for every SessionService instance, regardless of
            // which interface reference a caller holds. This test calls through the base CDP4Web interface directly to
            // prove that boundary holds, not just through the local ISessionService callers actually use.
            var session = CreateSessionMock(true);
            InjectSession(this.sessionService, session.Object);

            CDP4Web.Services.SessionService.ISessionService baseInterfaceReference = this.sessionService;
            var siteDirectory = new SiteDirectory();
            var domain = new DomainOfExpertise();
            siteDirectory.Domain.Add(domain);

            var result = await baseInterfaceReference.CreateOrUpdateThings(siteDirectory.Clone(false), [domain]);

            Assert.Multiple(() =>
            {
                Assert.That(result.IsFailed, Is.True, "the guard must apply even through the base CDP4Web interface");
                session.Verify(x => x.Write(It.IsAny<OperationContainer>(), It.IsAny<IEnumerable<string>>()), Times.Never);
            });
        }

        [Test]
        public void VerifyRefreshSessionIsSkippedWhenReadOnly()
        {
            // The file DAL behind an Annex C3 archive session does not support the refresh read and throws
            var session = CreateSessionMock(true);
            session.Setup(x => x.Refresh()).ThrowsAsync(new NotSupportedException());
            InjectSession(this.sessionService, session.Object);

            CDP4Web.Services.SessionService.ISessionService baseInterfaceReference = this.sessionService;

            Assert.Multiple(() =>
            {
                Assert.That(async () => await this.sessionService.RefreshSession(), Throws.Nothing);
                Assert.That(async () => await baseInterfaceReference.RefreshSession(), Throws.Nothing);
                session.Verify(x => x.Refresh(), Times.Never);
            });
        }

        [Test]
        public async Task VerifyRefreshSessionRefreshesAServerSession()
        {
            var session = CreateSessionMock(false);
            session.Setup(x => x.Refresh()).Returns(Task.CompletedTask);
            InjectSession(this.sessionService, session.Object);

            await this.sessionService.RefreshSession();

            session.Verify(x => x.Refresh(), Times.Once);
        }

        [Test]
        public void VerifyIsReadOnly()
        {
            Assert.Multiple(() =>
            {
                Assert.That(this.sessionService.IsReadOnly, Is.False, "a service without an open session is not read only");

                InjectSession(this.sessionService, CreateSessionMock(true).Object);
                Assert.That(this.sessionService.IsReadOnly, Is.True);

                InjectSession(this.sessionService, CreateSessionMock(false).Object);
                Assert.That(this.sessionService.IsReadOnly, Is.False);
            });
        }

        [Test]
        public async Task VerifyOpenArchiveSession()
        {
            var missingArchive = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.zip");

            Assert.Multiple(async () =>
            {
                Assert.That(async () => await this.sessionService.OpenArchiveSession(null, "user", "pass"), Throws.ArgumentNullException);
                Assert.That(async () => await this.sessionService.OpenArchiveSession(missingArchive, null, "pass"), Throws.ArgumentNullException);

                var result = await this.sessionService.OpenArchiveSession(missingArchive, "user", "pass");
                Assert.That(result.IsFailed, Is.True);
                Assert.That(this.sessionService.IsSessionOpen, Is.False);
            });
        }

        /// <summary>
        /// Verifies that <see cref="SessionService.OpenArchiveSession" /> accepts a null or empty password, which is what
        /// an unencrypted Annex C3 archive is opened with. CDP4Dal's <c>Credentials</c> throws
        /// <see cref="ArgumentNullException" /> for such a password, which used to surface as the generic "could not be
        /// opened" failure before the archive was even read. The archive here is a zip without any Annex C3 content, so
        /// opening it still fails, but it must fail while reading the archive and not while building the credentials.
        /// </summary>
        [Test]
        public async Task VerifyOpenArchiveSessionAcceptsAnEmptyPassword()
        {
            var archive = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.zip");

            try
            {
                using (var zip = ZipFile.Open(archive, ZipArchiveMode.Create))
                {
                    zip.CreateEntry("readme.txt");
                }

                var nullPasswordResult = await this.sessionService.OpenArchiveSession(archive, "user", null);
                var emptyPasswordResult = await this.sessionService.OpenArchiveSession(archive, "user", string.Empty);
                var passwordResult = await this.sessionService.OpenArchiveSession(archive, "user", "pass");

                Assert.Multiple(() =>
                {
                    Assert.That(nullPasswordResult.IsFailed, Is.True);
                    Assert.That(emptyPasswordResult.IsFailed, Is.True);
                    Assert.That(nullPasswordResult.Errors[0].Message, Is.Not.EqualTo("The file could not be opened as an Annex C3 archive"));
                    Assert.That(emptyPasswordResult.Errors[0].Message, Is.Not.EqualTo("The file could not be opened as an Annex C3 archive"));
                    Assert.That(nullPasswordResult.Errors[0].Message, Is.EqualTo(passwordResult.Errors[0].Message));
                    Assert.That(emptyPasswordResult.Errors[0].Message, Is.EqualTo(passwordResult.Errors[0].Message));
                    Assert.That(this.sessionService.IsSessionOpen, Is.False);
                });
            }
            finally
            {
                System.IO.File.Delete(archive);
            }
        }

        [Test]
        public async Task VerifyOpenArchiveSessionRecoversFromAnUnexpectedException()
        {
            // A malformed archive can fail in ways the DAL does not surface as UnauthorizedAccessException or
            // FileLoadException. "not a valid uri" makes `new Uri(archivePath)` throw UriFormatException, a type neither
            // existing catch handles, to prove the catch-all keeps such a failure from escaping and tearing down the
            // circuit, and that it still clears the session so a broken open never leaves it half-assigned.
            var result = await this.sessionService.OpenArchiveSession("not a valid uri", "user", "pass");

            Assert.Multiple(() =>
            {
                Assert.That(result.IsFailed, Is.True);
                Assert.That(this.sessionService.IsSessionOpen, Is.False);
            });
        }

        /// <summary>
        /// Writes a new <see cref="DomainOfExpertise" /> contained by a clone of a cached <see cref="SiteDirectory" />, the
        /// shape a transaction needs
        /// </summary>
        /// <param name="write">The write to perform, given the clone and the new domain</param>
        /// <returns>A <see cref="Task{T}" /> with the <see cref="Result" /> of the write</returns>
        private Task<Result> WriteNewDomain(Func<SiteDirectory, DomainOfExpertise, Task<Result>> write)
        {
            var cache = new ConcurrentDictionary<CacheKey, Lazy<Thing>>();
            var siteDirectory = new SiteDirectory(Guid.NewGuid(), cache, this.uri);
            cache.TryAdd(new CacheKey(siteDirectory.Iid, null), new Lazy<Thing>(() => siteDirectory));

            var clone = siteDirectory.Clone(false);
            var domain = new DomainOfExpertise();
            clone.Domain.Add(domain);
            return write(clone, domain);
        }

        /// <summary>
        /// Creates a <see cref="Mock{T}" /> of <see cref="ISession" /> that reports an open session backed by a
        /// <see cref="IDal" /> with the provided read-only state
        /// </summary>
        /// <param name="isDalReadOnly">A value indicating whether the mocked <see cref="IDal" /> is read only</param>
        /// <returns>The configured <see cref="Mock{T}" /></returns>
        private static Mock<ISession> CreateSessionMock(bool isDalReadOnly)
        {
            var dal = new Mock<IDal>();
            dal.Setup(x => x.IsReadOnly).Returns(isDalReadOnly);

            var session = new Mock<ISession>();
            session.Setup(x => x.Dal).Returns(dal.Object);
            session.Setup(x => x.RetrieveSiteDirectory()).Returns(new SiteDirectory());
            session.Setup(x => x.Write(It.IsAny<OperationContainer>(), It.IsAny<IEnumerable<string>>())).Returns(Task.CompletedTask);
            session.Setup(x => x.Write(It.IsAny<OperationContainer>())).Returns(Task.CompletedTask);
            return session;
        }

        /// <summary>
        /// Assigns the provided <see cref="ISession" /> onto the CDP4Web <c>SessionService</c> base class, whose
        /// <c>Session</c> property only exposes an <c>internal</c> setter
        /// </summary>
        /// <param name="service">The <see cref="SessionService" /> to assign the session on</param>
        /// <param name="session">The <see cref="ISession" /> to assign</param>
        private static void InjectSession(SessionService service, ISession session)
        {
            typeof(CDP4Web.Services.SessionService.SessionService)
                .GetProperty(nameof(CDP4Web.Services.SessionService.SessionService.Session))
                .SetValue(service, session);
        }
    }
}
