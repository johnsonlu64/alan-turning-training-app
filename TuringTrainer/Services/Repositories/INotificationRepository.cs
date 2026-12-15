using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.Services.Repositories;

public interface INotificationRepository
{
    ObservableCollection<Notification> Notifications { get; }
    Task SelectNotificationsForCoach(Guid coachId, Guid? organizationId);
}
