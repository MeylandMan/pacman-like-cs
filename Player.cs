namespace PacmanClone;

public sealed class Player : Entity
{
    private const int Speed = 3;

    /// <summary>Direction demandée par le joueur, appliquée dès que le couloir le permet.</summary>
    public Direction Desired { get; set; }

    /// <summary>Dernière direction suivie, pour orienter le sprite à l'arrêt.</summary>
    public Direction Facing { get; private set; } = Direction.Right;

    public void Update(Maze maze)
    {
        if (AtCenter)
        {
            if (maze.CanMove(Col, Row, Desired, allowDoor: false))
                Dir = Desired;
            else if (!maze.CanMove(Col, Row, Dir, allowDoor: false))
                Dir = Direction.None;
        }
        else if (Dir != Direction.None && Desired == Dir.Opposite())
        {
            Dir = Desired; // demi-tour possible n'importe quand
        }

        if (Dir != Direction.None) Facing = Dir;
        Move(Speed);
    }
}
