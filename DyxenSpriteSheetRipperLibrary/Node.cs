namespace DyxenSpriteSheetRipperLibrary;
public class Node
{
    public Node? Parent;
    public Tile Tile;
    public int Cost;
    public int Heuristic;
    public int TotalCost => Cost + Heuristic;
}
