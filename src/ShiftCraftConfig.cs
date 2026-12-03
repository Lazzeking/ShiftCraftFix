namespace ShiftCraftFix;

public class ShiftCraftConfig
{
    // Once the inventory is full, false crafts the rest of the same recipe onto the ground, as vanilla does; true drops
    // only the rest of a craft that did not fit and leaves the other ingredients in the grid
    public bool DropOnlyLeftovers { get; set; } = false;
}
