using System.Collections.Generic;

namespace Deck.Rules
{
    public enum EventKind
    {
        CombatStarted, RoundStarted, IntentSet, CardDrawn, CardPlayed, Damaged, Blocked, Healed, Marked,
        Taunting, Summoned, Equipped, ReactionArmed, ReactionTriggered, CurseAdded, Downed, Died,
        PlayerEndedTurn, Warded,
        ChapterStarted, RewardOffered, RewardTaken, CampStarted, CampChosen, CampRevealed, Rested, Forged, ForgeFailed, Watched, Defiled, RunWon, RunLost, ShadowStruck, Sabotage, RoleRevealed, ObjectiveAssigned, ObjectiveCompleted, CorruptionChanged, VoteStarted, VoteCast, VoteRevealed, Unmasked, Clue, MapRevealed, PathChoiceStarted, PathVoted, PathChosen, EventStarted, EventOptions, EventChosen, EventResolved, MonsterTurnStarted, Victory, Defeat, Shuffled, EnergyGained
    }

    public enum Visibility { Public, Private, HostOnly }

    public sealed class GameEvent
    {
        public EventKind Kind;
        public Visibility Visibility = Visibility.Public;
        public int ForPlayer = -1;
        public int SourceId = -1;
        public int TargetId = -1;
        public int Amount;
        public string Text;

        public override string ToString() => Text ?? Kind.ToString();
    }

    public sealed class Result
    {
        public bool Ok;
        public string Error;
        public List<GameEvent> Events = new List<GameEvent>();

        public static Result Fail(string error) => new Result { Ok = false, Error = error };
    }
}
