using System.Collections.Generic;
using Verse;
using Verse.AI;

namespace Move_Together
{
    public sealed class MoveGroupMember : IExposable
    {
        public Pawn pawn;
        public Job job;
        public int jobLoadId;

        public MoveGroupMember()
        {
        }

        public MoveGroupMember(Pawn pawn, Job job)
        {
            this.pawn = pawn;
            this.job = job;
            jobLoadId = job.loadID;
        }

        public void ExposeData()
        {
            Scribe_References.Look(ref pawn, "pawn");
            Scribe_References.Look(ref job, "job");
            Scribe_Values.Look(ref jobLoadId, "jobLoadId", -1);
        }
    }

    public sealed class MoveGroupRecord : IExposable
    {
        public List<MoveGroupMember> members = new List<MoveGroupMember>();

        public void ExposeData()
        {
            Scribe_Collections.Look(ref members, "members", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && members == null)
            {
                members = new List<MoveGroupMember>();
            }
        }
    }

    public readonly struct PaceAdjustment
    {
        public readonly Job Job;
        public readonly int JobLoadId;
        public readonly float Cardinal;
        public readonly float Diagonal;

        public PaceAdjustment(Job job, float cardinal, float diagonal)
        {
            Job = job;
            JobLoadId = job.loadID;
            Cardinal = cardinal;
            Diagonal = diagonal;
        }
    }
}
