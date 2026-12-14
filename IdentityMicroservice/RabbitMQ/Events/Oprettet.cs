namespace IdentityMicroservice.RabbitMQ.Events;

public class Oprettet
{
    public Guid Id { get; set; }
    public Guid MedlemsId { get; set; }
    public string FullName { get; set; }
        
}