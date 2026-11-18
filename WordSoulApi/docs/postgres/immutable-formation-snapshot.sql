-- ============================================================================
-- WordSoul (Vocamon) Database Migration - Phase 2 Reference Script
-- Trigger: TR_BattleSessions_ImmutableFormationSnapshot (ADR-004)
-- Engine: PostgreSQL 14+ / PL/pgSQL
-- Purpose: Bảo đảm tính bất biến của Snapshot đội hình thi đấu sau MATCH_INIT (Status <> 0)
-- Đối chiếu: Khớp ngữ nghĩa 100% với trigger T-SQL trong migration 20260907070550
-- ============================================================================

CREATE OR REPLACE FUNCTION tr_battlesessions_immutableformationsnapshot()
RETURNS TRIGGER AS $$
BEGIN
    -- Chỉ kiểm tra khi bản ghi cũ không ở trạng thái MATCH_INIT (Status = 0)
    IF OLD."Status" <> 0 THEN
        IF (NEW."FormationSnapshotJson" IS DISTINCT FROM OLD."FormationSnapshotJson")
           OR (NEW."FormationSnapshotDigest" IS DISTINCT FROM OLD."FormationSnapshotDigest")
           OR (NEW."FormationSnapshotVersion" IS DISTINCT FROM OLD."FormationSnapshotVersion")
           OR (NEW."FormationSnapshottedAtUtc" IS DISTINCT FROM OLD."FormationSnapshottedAtUtc")
        THEN
            RAISE EXCEPTION 'Formation snapshot is immutable after MATCH_INIT.'
                USING ERRCODE = 'check_violation';
        END IF;
    END IF;

    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

-- Gắn trigger BEFORE UPDATE trên bảng BattleSessions
DROP TRIGGER IF EXISTS "TR_BattleSessions_ImmutableFormationSnapshot" ON "BattleSessions";

CREATE TRIGGER "TR_BattleSessions_ImmutableFormationSnapshot"
BEFORE UPDATE ON "BattleSessions"
FOR EACH ROW
EXECUTE FUNCTION tr_battlesessions_immutableformationsnapshot();
