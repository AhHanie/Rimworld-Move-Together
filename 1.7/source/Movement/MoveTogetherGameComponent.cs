using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace Move_Together
{
    public sealed class MoveTogetherGameComponent : GameComponent
    {
        private struct Candidate
        {
            public MoveGroupMember member;
            public float cardinal;
            public float diagonal;
            public IntVec3 position;
            public int id;
        }

        private const int ReconcileInterval = 30;
        private const float HysteresisFactor = 1.5f;

        public static readonly Dictionary<int, PaceAdjustment> Followers = new Dictionary<int, PaceAdjustment>();

        public static MoveTogetherGameComponent Instance;

        private static readonly List<Candidate> Candidates = new List<Candidate>();
        private static readonly List<int> Parents = new List<int>();
        private static readonly List<int> ClusterSizes = new List<int>();
        private static readonly List<int> ClusterPace = new List<int>();

        private static HashSet<long> linksPrev = new HashSet<long>();
        private static HashSet<long> linksCur = new HashSet<long>();

        private HashSet<Pawn> disabled = new HashSet<Pawn>();
        private List<MoveGroupRecord> groups = new List<MoveGroupRecord>();
        private int countdown;

        public MoveTogetherGameComponent(Game game)
        {
            Instance = this;
            Followers.Clear();
            ClearLinks();
        }

        public bool IsEnabled(Pawn pawn)
        {
            return !disabled.Contains(pawn);
        }

        public void SetEnabled(Pawn pawn, bool enabled)
        {
            if (enabled)
            {
                disabled.Remove(pawn);
                return;
            }
            if (disabled.Add(pawn) && groups.Count > 0)
            {
                Reconcile();
            }
        }

        public void RegisterOrder(List<Pawn> pawns, List<IntVec3> dests)
        {
            int count = pawns.Count;
            if (count < 2 || dests.Count != count)
            {
                return;
            }
            MoveGroupRecord group = null;
            Map map = null;
            for (int i = 0; i < count; i++)
            {
                Pawn pawn = pawns[i];
                IntVec3 dest = dests[i];
                if (!dest.IsValid || pawn == null || !pawn.Spawned || !pawn.Drafted || pawn.Faction != Faction.OfPlayer || disabled.Contains(pawn))
                {
                    continue;
                }
                if (map == null)
                {
                    map = pawn.Map;
                }
                else if (pawn.Map != map)
                {
                    continue;
                }
                Job job = FindGotoJob(pawn, dest);
                if (job == null)
                {
                    continue;
                }
                if (group == null)
                {
                    group = new MoveGroupRecord();
                }
                group.members.Add(new MoveGroupMember(pawn, job));
            }
            if (group == null || group.members.Count < 2)
            {
                return;
            }
            for (int i = 0; i < group.members.Count; i++)
            {
                RemoveJobFromGroups(group.members[i].job);
            }
            groups.Add(group);
            Reconcile();
        }

        public override void GameComponentTick()
        {
            if (groups.Count == 0)
            {
                return;
            }
            if (--countdown > 0)
            {
                return;
            }
            Reconcile();
        }

        public override void FinalizeInit()
        {
            Followers.Clear();
            ClearLinks();
            if (groups.Count > 0)
            {
                Reconcile();
            }
        }

        private static void ClearLinks()
        {
            linksPrev.Clear();
            linksCur.Clear();
        }

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                disabled.RemoveWhere(IsStale);
                Reconcile();
            }
            Scribe_Collections.Look(ref disabled, "disabledPawns", LookMode.Reference);
            Scribe_Collections.Look(ref groups, "groups", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                if (disabled == null)
                {
                    disabled = new HashSet<Pawn>();
                }
                else
                {
                    disabled.RemoveWhere(IsStale);
                }
                if (groups == null)
                {
                    groups = new List<MoveGroupRecord>();
                }
                else
                {
                    groups.RemoveAll(IsNullGroup);
                }
            }
        }

        private static bool IsStale(Pawn pawn)
        {
            return pawn == null || pawn.Destroyed || pawn.Dead;
        }

        private static bool IsNullGroup(MoveGroupRecord group)
        {
            return group == null;
        }

        private static Job FindGotoJob(Pawn pawn, IntVec3 dest)
        {
            Pawn_JobTracker jobs = pawn.jobs;
            if (jobs == null)
            {
                return null;
            }
            Job current = jobs.curJob;
            if (IsGotoTo(current, dest))
            {
                return current;
            }
            JobQueue queue = jobs.jobQueue;
            for (int i = queue.Count - 1; i >= 0; i--)
            {
                Job queued = queue[i].job;
                if (IsGotoTo(queued, dest))
                {
                    return queued;
                }
            }
            return null;
        }

        private static bool IsGotoTo(Job job, IntVec3 dest)
        {
            return job != null && job.def == JobDefOf.Goto && job.playerForced && job.targetA.Cell == dest;
        }

        private void RemoveJobFromGroups(Job job)
        {
            for (int g = 0; g < groups.Count; g++)
            {
                List<MoveGroupMember> members = groups[g].members;
                for (int i = members.Count - 1; i >= 0; i--)
                {
                    if (members[i].job == job)
                    {
                        members.RemoveAt(i);
                    }
                }
            }
        }

        private bool IsMemberValid(MoveGroupMember member)
        {
            if (member == null)
            {
                return false;
            }
            Pawn pawn = member.pawn;
            Job job = member.job;
            if (pawn == null || job == null || job.loadID != member.jobLoadId)
            {
                return false;
            }
            if (!pawn.Spawned || !pawn.Drafted || disabled.Contains(pawn))
            {
                return false;
            }
            Pawn_JobTracker jobs = pawn.jobs;
            return jobs != null && (ReferenceEquals(jobs.curJob, job) || jobs.jobQueue.Contains(job));
        }

        private void Reconcile()
        {
            Followers.Clear();
            linksCur.Clear();
            countdown = ReconcileInterval;
            for (int g = groups.Count - 1; g >= 0; g--)
            {
                List<MoveGroupMember> members = groups[g].members;
                for (int i = members.Count - 1; i >= 0; i--)
                {
                    if (!IsMemberValid(members[i]))
                    {
                        members.RemoveAt(i);
                    }
                }
                if (members.Count < 2)
                {
                    groups.RemoveAt(g);
                    continue;
                }
                ApplyPace(members);
            }
            HashSet<long> swap = linksPrev;
            linksPrev = linksCur;
            linksCur = swap;
            if (groups.Count == 0)
            {
                ClearLinks();
            }
        }

        private static long LinkKey(int idA, int idB)
        {
            return idA < idB ? ((long)idA << 32) | (uint)idB : ((long)idB << 32) | (uint)idA;
        }

        private static int Find(int x)
        {
            while (Parents[x] != x)
            {
                Parents[x] = Parents[Parents[x]];
                x = Parents[x];
            }
            return x;
        }

        private static void ApplyPace(List<MoveGroupMember> members)
        {
            // 1. Collect candidates.
            Candidates.Clear();
            for (int i = 0; i < members.Count; i++)
            {
                MoveGroupMember member = members[i];
                Pawn_JobTracker jobs = member.pawn.jobs;
                if (!ReferenceEquals(jobs.curJob, member.job))
                {
                    continue;
                }
                JobDriver driver = jobs.curDriver;
                if (driver != null && driver.locomotionUrgencySameAs != null)
                {
                    continue;
                }
                Pawn pawn = member.pawn;
                Candidates.Add(new Candidate
                {
                    member = member,
                    cardinal = pawn.TicksPerMoveCardinal,
                    diagonal = pawn.TicksPerMoveDiagonal,
                    position = pawn.Position,
                    id = pawn.thingIDNumber
                });
            }
            int count = Candidates.Count;
            if (count < 2)
            {
                return;
            }

            // 2. Link nearby pairs (with hysteresis) and cluster them.
            float joinRadius = ModSettings.JoinRadius;
            float leaveRadius = joinRadius * HysteresisFactor;
            float joinSq = joinRadius * joinRadius;
            float leaveSq = leaveRadius * leaveRadius;
            Parents.Clear();
            ClusterSizes.Clear();
            ClusterPace.Clear();
            for (int i = 0; i < count; i++)
            {
                Parents.Add(i);
                ClusterSizes.Add(0);
                ClusterPace.Add(-1);
            }
            for (int i = 0; i < count; i++)
            {
                for (int j = i + 1; j < count; j++)
                {
                    float distSq = (Candidates[i].position - Candidates[j].position).LengthHorizontalSquared;
                    long key = LinkKey(Candidates[i].id, Candidates[j].id);
                    if (distSq <= joinSq || (distSq <= leaveSq && linksPrev.Contains(key)))
                    {
                        linksCur.Add(key);
                        int rootI = Find(i);
                        int rootJ = Find(j);
                        if (rootI != rootJ)
                        {
                            Parents[rootJ] = rootI;
                        }
                    }
                }
            }

            // 3. Pace each cluster of 2+ pawns by its slowest member.
            for (int i = 0; i < count; i++)
            {
                int root = Find(i);
                ClusterSizes[root]++;
                int best = ClusterPace[root];
                if (best < 0 || Candidates[i].cardinal > Candidates[best].cardinal)
                {
                    ClusterPace[root] = i;
                }
            }
            for (int i = 0; i < count; i++)
            {
                int root = Find(i);
                int pace = ClusterPace[root];
                if (ClusterSizes[root] < 2 || i == pace)
                {
                    continue;
                }
                Candidate candidate = Candidates[i];
                float extraCardinal = Candidates[pace].cardinal - candidate.cardinal;
                float extraDiagonal = Candidates[pace].diagonal - candidate.diagonal;
                if (extraCardinal < 0f)
                {
                    extraCardinal = 0f;
                }
                if (extraDiagonal < 0f)
                {
                    extraDiagonal = 0f;
                }
                if (extraCardinal > 0f || extraDiagonal > 0f)
                {
                    Followers[candidate.member.pawn.thingIDNumber] = new PaceAdjustment(candidate.member.job, extraCardinal, extraDiagonal);
                }
            }
        }
    }
}
