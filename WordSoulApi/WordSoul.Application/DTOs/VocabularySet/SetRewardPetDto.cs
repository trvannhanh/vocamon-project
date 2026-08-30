namespace WordSoul.Application.DTOs.VocabularySet
{
    public class SetRewardPetDto
    {
        public int PetId { get; set; }
        [System.ComponentModel.DataAnnotations.Range(typeof(double), "0.0000001", "1")]
        public double DropRate { get; set; } = 1.0;
        public bool ConfirmHighImpactChange { get; set; }
    }
}
