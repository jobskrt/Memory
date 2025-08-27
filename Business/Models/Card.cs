namespace Business.Models;

public class Card
{
    public int Id { get; set; }
    public string Value { get; set; }
    public bool IsRevealed { get; set; }
    public bool IsMatched { get; set; }
    
    public Card(int id, string value)
    {
        Id = id;
        Value = value;
        IsRevealed = false;
        IsMatched = false;
    }
}