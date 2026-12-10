using EduHub.Application.Common;
using EduHub.Application.Registrations;
using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace EduHub.Tests.Registrations;

public class RegisterForEventTests
{
    private static RegisterForEventCommandHandler CreateHandler(
        Mock<IEventRepository> eventsMock,
        Mock<IRegistrationRepository> regsMock,
        Mock<IUnitOfWork> uowMock)
        => new(
            eventsMock.Object,
            regsMock.Object,
            uowMock.Object,
            NullLogger<RegisterForEventCommandHandler>.Instance);

    [Fact]
    public async Task Register_Valid_AddsAndSavesOnce()
    {
        var clubId = Guid.NewGuid();
        var ev = Event.Create("Tech Talk", clubId, DateTime.UtcNow.AddDays(5), 10);
        var memberId = Guid.NewGuid();

        var eventsMock = new Mock<IEventRepository>();
        eventsMock.Setup(e => e.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var regsMock = new Mock<IRegistrationRepository>();
        regsMock.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        regsMock.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        regsMock.Setup(r => r.CountActiveByEventIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(3);

        var uowMock = new Mock<IUnitOfWork>();
        uowMock.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        var handler = CreateHandler(eventsMock, regsMock, uowMock);

        var result = await handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id));

        Assert.Equal(memberId, result.MemberId);
        Assert.Equal(ev.Id, result.EventId);
        Assert.Equal("Pending", result.Status);
        regsMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Once);
        uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Register_UnknownEvent_ThrowsNotFound()
    {
        var eventsMock = new Mock<IEventRepository>();
        eventsMock.Setup(e => e.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Event?)null);

        var regsMock = new Mock<IRegistrationRepository>();
        var uowMock = new Mock<IUnitOfWork>();

        var handler = CreateHandler(eventsMock, regsMock, uowMock);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new RegisterForEventCommand(Guid.NewGuid(), Guid.NewGuid())));
        uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_Duplicate_ThrowsConflict()
    {
        var ev = Event.Create("Tech Talk", Guid.NewGuid(), DateTime.UtcNow.AddDays(5), 10);
        var memberId = Guid.NewGuid();

        var eventsMock = new Mock<IEventRepository>();
        eventsMock.Setup(e => e.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var regsMock = new Mock<IRegistrationRepository>();
        regsMock.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        regsMock.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var uowMock = new Mock<IUnitOfWork>();

        var handler = CreateHandler(eventsMock, regsMock, uowMock);

        await Assert.ThrowsAsync<ConflictException>(
            () => handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));
        uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Register_WhenFull_ThrowsBusinessRule()
    {
        var ev = Event.Create("Mini Workshop", Guid.NewGuid(), DateTime.UtcNow.AddDays(5), 2);
        var memberId = Guid.NewGuid();

        var eventsMock = new Mock<IEventRepository>();
        eventsMock.Setup(e => e.GetByIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ev);

        var regsMock = new Mock<IRegistrationRepository>();
        regsMock.Setup(r => r.MemberExistsAsync(memberId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        regsMock.Setup(r => r.ExistsAsync(memberId, ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        regsMock.Setup(r => r.CountActiveByEventIdAsync(ev.Id, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var uowMock = new Mock<IUnitOfWork>();

        var handler = CreateHandler(eventsMock, regsMock, uowMock);

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => handler.HandleAsync(new RegisterForEventCommand(memberId, ev.Id)));
        regsMock.Verify(r => r.Add(It.IsAny<Registration>()), Times.Never);
        uowMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
