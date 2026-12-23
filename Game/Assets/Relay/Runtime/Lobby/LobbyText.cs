using Relay.Client.Rooms;

namespace Relay.Game
{
    /// <summary>Something that went wrong, in plain words: what happened, and what he can do now.</summary>
    public readonly struct Trouble
    {
        public Trouble(string what, string todo) => (What, Todo) = (what, todo);

        public string What { get; }
        public string Todo { get; }
        public bool IsNone => What == null;
    }

    /// <summary>The words of the screens around a match.</summary>
    public static class LobbyText
    {
        /// <summary>Why the service cannot be used, or a press did not reach it.</summary>
        public static Trouble Of(RoomProblem problem) => problem switch
        {
            RoomProblem.None => default,
            RoomProblem.NoAnswer => new Trouble("The game server does not answer.", "The game keeps trying. Check your internet if this stays."),
            RoomProblem.Busy => new Trouble("The game server is very busy.", "You do not have to do anything. The game keeps trying."),
            RoomProblem.TooManyFromHere => new Trouble("Too many people play over your internet line.", "Close the game on another PC, or wait. The game keeps trying."),
            RoomProblem.WrongVersion => new Trouble("Your game is out of date.", "Close the game, update it, and start it again."),
            RoomProblem.WrongProof => new Trouble("The game server could not check who you are.", "Close the game and start it again."),
            RoomProblem.SignedInElsewhere => new Trouble("You are playing in another window or on another PC.", "Close the game there. Then press \"Try again\" here."),
            RoomProblem.TooManyRooms => new Trouble("There is no free room right now.", "Wait a minute and try again. Or join a friend who has a room."),
            RoomProblem.ServiceIsEnding => new Trouble("The game server is about to restart.", "No new match can start. Try again in a few minutes."),
            RoomProblem.NoSuchMatch => new Trouble("This match is already over.", "Start a new one from your room."),
            RoomProblem.Replaced => default, // he has chosen something else since
            _ => new Trouble("The game and the game server do not understand each other.", "Close the game, update it, and start it again."),
        };

        /// <summary>Why a press did nothing. None when there is nothing to say: then the screen shows by itself what has changed.</summary>
        public static Trouble Of(RoomOutcome outcome) => outcome switch
        {
            RoomOutcome.NotNow => new Trouble("They are picking their heroes right now.", "Try again in a minute."),
            RoomOutcome.NoSuchCode => new Trouble("There is no room with this code.", "Check each letter with your friend. A room closes when everyone has left it."),
            RoomOutcome.TooManyTries => new Trouble("Too many wrong codes.", "Wait one minute. Then try again."),
            RoomOutcome.RoomIsFull => new Trouble("The room is full.", "Ask your friend to make room for you, or create your own."),
            RoomOutcome.LeaderSaidNo => new Trouble("The leader took you out of this room.", "Only the leader can let you back in."),
            RoomOutcome.MatchIsRunning => new Trouble("Your friends are already playing.", "Wait until their match is over. Then use the same code."),
            RoomOutcome.InAnotherRoom => new Trouble("You are still in another room.", "Go back into it, or leave it first."),
            RoomOutcome.OnlyTheLeader => new Trouble("Only the leader of the room can do that.", "Ask the leader."),
            RoomOutcome.SeatIsTaken => new Trouble("Somebody else was faster. That seat is taken.", "Choose another seat, or ask for a swap."),
            RoomOutcome.SeatsAreEmpty => new Trouble("Some seats are still free.", "Fill them with bots, or wait for friends."),
            RoomOutcome.HeroIsTaken => new Trouble("Somebody in your team was faster with this hero.", "Pick another one."),
            RoomOutcome.NoSuchHero => new Trouble("This hero cannot be played right now.", "Pick another one."),
            RoomOutcome.NoSuchBotLevel => new Trouble("The game server does not have bots of this strength.", "Choose another strength."),
            RoomOutcome.TooSoon => new Trouble("That was too fast.", "Wait a moment and press it again."),
            RoomOutcome.IdUsedTwice => new Trouble("Something in the game went wrong with that press.", "Press it again."),
            RoomOutcome.NoSuchAction => new Trouble("The game server does not know this button.", "Close the game, update it, and start it again."),
            _ => default, // Done, and what he sees for himself: Outdated, NotInARoom, NobodyThere
        };

        /// <summary>Why he is at the start again.</summary>
        public static Trouble Of(RoomGoodbye goodbye) => goodbye switch
        {
            RoomGoodbye.Removed => new Trouble("The leader took you out of the room.", "Only the leader can let you back in. You can create your own room."),
            RoomGoodbye.NotHeardOf => new Trouble("Your game was not heard of for a minute, so you lost your seat.", "Join again with the code."),
            RoomGoodbye.DidNotStay => new Trouble("You did not press \"Play again\", so your friends went on without you.", "Join again with the code."),
            RoomGoodbye.RoomExpired => new Trouble("Nothing happened in your room for an hour, so it was closed.", "Create a new one."),
            _ => default,
        };

        public static readonly Trouble Forgotten = new Trouble("The game server was restarted, and your room is gone.", "Create a new one and send your friends the new code.");
        public static readonly Trouble LineLost = new Trouble("The line to the game server is gone.", "You keep your seat for a minute. The game keeps trying.");
        public static readonly Trouble Ending = new Trouble("The game server is about to restart.", "What you play goes on. No new match can start for a few minutes.");
        public static readonly Trouble MatchLineLost = new Trouble("The line to the match is gone.", "A bot plays for you. The game keeps trying to bring you back.");

        /// <summary>Why the room is open again although a match was about to start. Null for no reason.</summary>
        /// <param name="names">Of those it is about, such as "Tom and Ali". Null when nobody knows.</param>
        public static string Of(RoomNote note, string names) => note switch
        {
            RoomNote.Declined => $"{names ?? "Somebody"} said \"Not now\".",
            RoomNote.NotAllReady => $"{names ?? "Somebody"} did not answer in time.",
            RoomNote.SomeoneLeft => $"{names ?? "Somebody"} left.",
            RoomNote.SomeoneJoined => $"{names ?? "Somebody"} has just come in. Start once more.",
            RoomNote.NotAllLoaded => $"{names ?? "Somebody"} could not get into the match in time. Start once more.",
            RoomNote.MatchWasVoid => "The match broke off. It does not count. Start once more.",
            _ => null,
        };

        public static string Of(RoomRole role) => role switch { RoomRole.Solo => "Upper lane", RoomRole.Jungle => "Jungle", _ => "Lower lane" };
        public static string Of(RoomSide side) => side == RoomSide.West ? "Blue" : "Red";

        /// <summary>A word for each letter of a code, because C, D, G, T and V sound the same on a bad line.</summary>
        public static string Word(char letter) => letter switch
        {
            'C' => "Cat", 'D' => "Dog", 'F' => "Fox", 'G' => "Goat", 'H' => "Horse", 'J' => "Jaguar", 'K' => "Koala", 'M' => "Mouse", 'N' => "Newt", 'P' => "Panda",
            'Q' => "Quail", 'R' => "Rabbit", 'T' => "Tiger", 'V' => "Viper", 'W' => "Wolf", 'X' => "X-ray", 'Y' => "Yak",
            '3' => "three", '4' => "four", '6' => "six", '7' => "seven", '9' => "nine",
            _ => "",
        };

        /// <summary>What can be in a code. The service makes them of these.</summary>
        public const string CodeLetters = "CDFGHJKMNPQRTVWXY34679";

        public const int CodeLength = 6;
    }
}
