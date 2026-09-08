\set ON_ERROR_STOP on

\connect "AxiPlusDb"

DO $seed$
DECLARE
    student_id uuid := 'c28b1ae1-bb0f-416d-abda-0619e7634884';
    user_id uuid := '38e43f0c-5200-4aef-9b3f-51b17fe5819e';
    foundation_batch uuid := '01a0233b-6e02-715b-afe9-957c879395e1';
    fullstack_batch uuid := 'f5202605-2500-4000-8000-000000000001';
    lesson_id uuid;
    assignment_id uuid;
    session_id uuid;
    week_no int;
    class_no int;
    module_no int;
    lesson_title text;
    assignment_titles text[] := ARRAY[
      'Digital Foundations and Career Plan','Programming Logic Practice','Git Portfolio Setup','Responsive Profile Page',
      'Semantic HTML Portfolio','Accessible Forms and Validation','CSS Flexbox Landing Page','CSS Grid Product Gallery',
      'JavaScript Fundamentals','DOM Task Manager','Fetch API Dashboard','Full-Stack Frontend Capstone'];
    lesson_titles text[] := ARRAY[
      'Orientation and Digital Foundations','Programming Logic Fundamentals','Git and GitHub Workflow','Web Fundamentals',
      'Semantic HTML and Accessibility','HTML Forms and Validation','CSS Selectors and Flexbox','CSS Grid and Responsive Design',
      'JavaScript Variables Functions and Arrays','DOM Events and State','Async JavaScript and Fetch API','Frontend Capstone Integration'];
BEGIN
  IF NOT EXISTS (SELECT 1 FROM "Students" WHERE "Id" = student_id) THEN
    RAISE EXCEPTION 'Child student does not exist';
  END IF;

  INSERT INTO "Batches" ("Id","Name","BatchNumber","TrackId","Level","Capacity","CurrentStrength","IsActive","CreatedAt")
  VALUES (fullstack_batch,'FSW-MAY-2026-001',1,2,'Beginner',30,1,true,'2026-06-22 09:00:00+00')
  ON CONFLICT ("Id") DO NOTHING;

  UPDATE "Students" SET "TrackId"=2,"BatchId"=fullstack_batch,"UpdatedAt"='2026-08-17 12:00:00+00'
   WHERE "Id"=student_id;

  -- Foundation modules (month 1) and HTML/CSS/JS (months 2-3) are completed.
  FOR module_no IN 1..7 LOOP
    IF NOT EXISTS (SELECT 1 FROM "StudentModules" WHERE "StudentId"=student_id AND "ModuleId"=module_no) THEN
      INSERT INTO "StudentModules" ("Id","StudentId","ModuleId","IsUnlocked","IsCompleted","ExamPassed","ExamAttempts","ProgressPercentage","Status","AssignedAt","CompletedAt")
      VALUES (gen_random_uuid(),student_id,module_no,true,true,true,1,100,4,
        '2026-05-25 09:00:00+00'::timestamptz + ((GREATEST(module_no-1,0)*4)||' days')::interval,
        CASE WHEN module_no <= 6 THEN '2026-06-21 16:00:00+00'::timestamptz ELSE '2026-08-16 16:00:00+00'::timestamptz END);
    ELSE
      UPDATE "StudentModules" SET "IsUnlocked"=true,"IsCompleted"=true,"ExamPassed"=true,"ExamAttempts"=1,
        "ProgressPercentage"=100,"Status"=4,"CompletedAt"=CASE WHEN module_no<=6 THEN '2026-06-21 16:00:00+00'::timestamptz ELSE '2026-08-16 16:00:00+00'::timestamptz END
      WHERE "StudentId"=student_id AND "ModuleId"=module_no;
    END IF;
  END LOOP;

  FOR week_no IN 1..12 LOOP
    module_no := CASE WHEN week_no=1 THEN 1 WHEN week_no=2 THEN 2 WHEN week_no=3 THEN 3 ELSE 7 END;
    lesson_title := lesson_titles[week_no];
    SELECT "Id" INTO lesson_id FROM "Lessons" WHERE "LessonCode"='CHILD-12W-'||lpad(week_no::text,2,'0') LIMIT 1;
    IF lesson_id IS NULL THEN
      lesson_id := gen_random_uuid();
      INSERT INTO "Lessons" ("Id","ModuleId","Title","Content","Order","IsPublished","CreatedAt","PracticeLink","Description",
        "CompletionRulesJson","ContentBlocksJson","Difficulty","EstimatedDurationMinutes","LearningOutcomesJson","LessonCode","LessonType",
        "PublishedAt","Status","ThumbnailUrl","UpdateReason","UpdatedAt","VersionNumber")
      VALUES (lesson_id,module_no,lesson_title,'Practical lesson with guided demonstration, individual exercise and review.',week_no,true,
        '2026-05-25 09:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,'','12-week verified learning history lesson.',
        '[{"type":"assignment","required":true}]','[]','Beginner',90,'["Explain the concept","Build a working solution","Review and improve the result"]',
        'CHILD-12W-'||lpad(week_no::text,2,'0'),'Workshop','2026-05-25 09:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,
        'Published','','Three-month Talent Passport demonstration','2026-08-17 12:00:00+00',1);
    END IF;

    IF NOT EXISTS (SELECT 1 FROM "StudentLessonProgresses" WHERE "StudentId"=student_id AND "LessonId"=lesson_id) THEN
      INSERT INTO "StudentLessonProgresses" ("Id","StudentId","LessonId","CreatedAt","Status","ReviewedAt","ReviewedById","MentorRemarks","IsCompleted","UserId","LastBlockReviewedAt","ReviewedBlockIdsJson")
      VALUES (gen_random_uuid(),student_id,lesson_id,'2026-05-25 09:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,
        2,'2026-05-30 15:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,NULL,
        CASE WHEN week_no IN (2,7,10) THEN 'Completed after feedback; clear improvement shown.' ELSE 'Completed independently with good quality.' END,
        true,user_id,'2026-05-30 15:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,'[]');
    END IF;

    SELECT "Id" INTO assignment_id FROM "Assignments" WHERE "Title"='W'||lpad(week_no::text,2,'0')||' - '||assignment_titles[week_no] LIMIT 1;
    IF assignment_id IS NULL THEN
      assignment_id := gen_random_uuid();
      INSERT INTO "Assignments" ("Id","BatchId","LessonId","Title","Description","DueAt","IsPublished","CreatedAt","UpdatedAt","AssignedMentorUserId","CreatedByUserId","SourceRole")
      VALUES (assignment_id,CASE WHEN week_no<=4 THEN foundation_batch ELSE fullstack_batch END,lesson_id,
        'W'||lpad(week_no::text,2,'0')||' - '||assignment_titles[week_no],
        'Weekly practical assignment with source code, output evidence and mentor review.',
        '2026-05-31 18:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,true,
        '2026-05-25 09:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,NULL,NULL,NULL,'Mentor');
    END IF;
    IF NOT EXISTS (SELECT 1 FROM "AssignmentSubmissions" WHERE "AssignmentId"=assignment_id AND "StudentId"=student_id) THEN
      INSERT INTO "AssignmentSubmissions" ("Id","AssignmentId","StudentId","SubmissionLink","Notes","Status","SubmittedAt","Feedback","CreatedAt","UpdatedAt")
      VALUES (gen_random_uuid(),assignment_id,student_id,'https://github.com/axi-demo/child-student/tree/main/week-'||lpad(week_no::text,2,'0'),
        'Completed solution, screenshots and short reflection.',2,
        '2026-05-30 14:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,
        CASE WHEN week_no IN (2,7,10) THEN 'Reviewed: feedback applied successfully.' ELSE 'Reviewed: meets requirements and demonstrates understanding.' END,
        '2026-05-30 14:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval,
        '2026-05-30 16:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval);
    END IF;

    -- Three 90-minute classes per week. 33 present, 2 late, 1 absent = 97.2% participation.
    FOR class_no IN 1..3 LOOP
      SELECT "Id" INTO session_id FROM "Sessions" WHERE "Title"='CHILD-W'||lpad(week_no::text,2,'0')||'-C'||class_no LIMIT 1;
      IF session_id IS NULL THEN
        session_id := gen_random_uuid();
        INSERT INTO "Sessions" ("Id","BatchId","Title","MeetLink","StartTime","EndTime","CreatedAt","UpdatedAt")
        VALUES (session_id,CASE WHEN week_no<=4 THEN foundation_batch ELSE fullstack_batch END,
          'CHILD-W'||lpad(week_no::text,2,'0')||'-C'||class_no,'https://meet.axionora.local/classroom',
          '2026-05-25 09:30:00+00'::timestamptz+((week_no-1)||' weeks')::interval+((class_no-1)*2||' days')::interval,
          '2026-05-25 11:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval+((class_no-1)*2||' days')::interval,
          '2026-05-20 09:00:00+00',NULL);
      END IF;
      IF NOT EXISTS (SELECT 1 FROM "Attendances" WHERE "SessionId"=session_id AND "StudentId"=student_id) THEN
        INSERT INTO "Attendances" ("Id","SessionId","StudentId","Status","CreatedAt","UpdatedAt")
        VALUES (gen_random_uuid(),session_id,student_id,
          CASE WHEN week_no=6 AND class_no=2 THEN 1 WHEN (week_no=4 AND class_no=3) OR (week_no=9 AND class_no=1) THEN 2 ELSE 0 END,
          '2026-05-25 11:05:00+00'::timestamptz+((week_no-1)||' weeks')::interval+((class_no-1)*2||' days')::interval,NULL);
      END IF;
    END LOOP;
  END LOOP;
END $seed$;

\connect "AxiForgeDb"

DO $forge$
DECLARE
  account_id uuid := '38e43f0c-5200-4aef-9b3f-51b17fe5819e';
  problem_ids uuid[];
  problem_id uuid;
  week_no int;
  attempt_no int;
  total int;
  passed int;
  result_status text;
BEGIN
  SELECT array_agg("Id" ORDER BY "CreatedAt") INTO problem_ids FROM (SELECT "Id","CreatedAt" FROM "CodingProblems" ORDER BY "CreatedAt" LIMIT 12) p;
  IF coalesce(array_length(problem_ids,1),0) < 12 THEN RAISE EXCEPTION 'At least 12 coding problems are required'; END IF;
  FOR week_no IN 1..12 LOOP
    problem_id := problem_ids[week_no];
    FOR attempt_no IN 1..CASE WHEN week_no IN (2,5,8,11) THEN 2 ELSE 1 END LOOP
      IF NOT EXISTS (SELECT 1 FROM "CodingSubmissions" WHERE "AccountId"=account_id AND "ProblemId"=problem_id AND "SubmittedAt"::date=('2026-05-29'::date+((week_no-1)*7)+attempt_no)) THEN
        total := 4 + (week_no % 3);
        IF attempt_no=1 AND week_no IN (2,5,8,11) THEN passed:=GREATEST(total-2,1); result_status:='Wrong Answer';
        ELSE passed:=total; result_status:='Accepted'; END IF;
        INSERT INTO "CodingSubmissions" ("Id","AccountId","ProblemId","Language","SourceCode","Status","Output","Error","PassedTests","TotalTests","SubmittedAt","LanguageId","RuntimeMilliseconds","MemoryKb","Judge0Tokens","Judge0RawResult")
        VALUES (gen_random_uuid(),account_id,problem_id,CASE WHEN week_no<=4 THEN 'javascript' ELSE 'html-css-js' END,
          '// Week '||week_no||' verified practice solution\nfunction solve(input) { return input; }',result_status,
          CASE WHEN result_status='Accepted' THEN 'All tests passed' ELSE 'Expected output mismatch' END,'',passed,total,
          ('2026-05-29 14:00:00+00'::timestamptz+((week_no-1)||' weeks')::interval+(attempt_no||' days')::interval),
          63,18+(week_no*1.7),12000+(week_no*180),'','{"source":"local-evaluator","verified":true}');
      END IF;
    END LOOP;
  END LOOP;
END $forge$;
