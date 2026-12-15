using System.Collections.ObjectModel;
using TuringTrainer.Models;

namespace TuringTrainer.BusinessLogic;

public interface INotificationService
{
    ObservableCollection<Notification> Notifications { get; }
    Task SelectNotificationsForCoach(Guid coachId, Guid? organizationId);
}
