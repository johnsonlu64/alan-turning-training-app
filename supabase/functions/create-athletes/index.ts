import { createClient } from "https://esm.sh/@supabase/supabase-js@2";

type AthleteRow = {
  email: string;
  password: string;
  firstName: string;
  middleInitial: string;
  lastName: string;
  className: string;
  sportName: string;
  bodyWeight: number;
  backSquat: number;
  benchPress: number;
  deadlift: number;
};

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });

const profileLiftIds = {
  benchPress: "d9036c3b-b69d-4945-b6d9-13f2b0e97edc",
  backSquat: "45db5851-46a2-4711-a0c0-5d307cd9967d",
  deadlift: "eb6223ee-414f-4ef2-84fb-759dc1aed107",
} as const;

function safeErrorMessage(error: unknown): string {
  if (error instanceof Error) return error.message;
  if (typeof error === "object" && error !== null && "message" in error) {
    const message = (error as { message?: unknown }).message;
    if (typeof message === "string" && message.trim()) return message;
  }
  return "Import failed.";
}

function readManagedKey(variableName: string, legacyVariableName: string): string | undefined {
  const managedValue = Deno.env.get(variableName);
  if (managedValue) {
    try {
      const keys = JSON.parse(managedValue) as Record<string, string>;
      if (keys.default) return keys.default;
    } catch {
      // Fall through to the legacy environment variable for local/older projects.
    }
  }
  return Deno.env.get(legacyVariableName) ?? undefined;
}

Deno.serve(async (request) => {
  if (request.method !== "POST") return json({ error: "POST is required." }, 405);

  const supabaseUrl = Deno.env.get("SUPABASE_URL");
  const secretKey = readManagedKey("SUPABASE_SECRET_KEYS", "SUPABASE_SERVICE_ROLE_KEY");
  const publishableKey = readManagedKey("SUPABASE_PUBLISHABLE_KEYS", "SUPABASE_ANON_KEY");
  if (!supabaseUrl || !secretKey || !publishableKey) return json({ error: "Function configuration is incomplete." }, 500);

  const authorization = request.headers.get("Authorization");
  if (!authorization?.startsWith("Bearer ")) return json({ error: "Authentication is required." }, 401);
  const accessToken = authorization.substring("Bearer ".length);

  const callerClient = createClient(supabaseUrl, publishableKey, {
    global: { headers: { Authorization: authorization } },
  });
  const adminClient = createClient(supabaseUrl, secretKey);

  const { data: authData, error: authError } = await callerClient.auth.getUser(accessToken);
  if (authError || !authData.user) return json({ error: "The coach session is invalid." }, 401);

  const { data: coach, error: coachError } = await adminClient
    .from("user")
    .select("user_id, is_coach")
    .eq("user_id", authData.user.id)
    .eq("is_coach", true)
    .maybeSingle();
  if (coachError || !coach) return json({ error: "Only coaches can add athletes." }, 403);

  let payload: { athletes?: AthleteRow[] };
  try {
    payload = await request.json();
  } catch {
    return json({ error: "Invalid JSON request." }, 400);
  }
  const athletes = payload.athletes ?? [];
  if (athletes.length === 0 || athletes.length > 5000) return json({ error: "Provide between 1 and 5,000 athletes." }, 400);

  const results: Array<{ email: string; success: boolean; error?: string }> = [];
  for (const athlete of athletes) {
    const safeEmail = (athlete.email ?? "").trim().toLowerCase();
    try {
      const enteredClass = (athlete.className ?? "").trim();
      const classNames = [enteredClass];
      if (/^\d+$/.test(enteredClass)) {
        classNames.push(`Class ${enteredClass}`);
      }

      let classRow: { class_id: string; organization_id: string } | null = null;
      for (const className of classNames) {
        const { data, error: classLookupError } = await adminClient
          .from("classes")
          .select("class_id, organization_id")
          .eq("coach_id", authData.user.id)
          .ilike("name", className)
          .limit(1)
          .maybeSingle();

        if (classLookupError) throw classLookupError;
        if (data) {
          classRow = data;
          break;
        }
      }

      if (!classRow) throw new Error("The class was not found for this coach.");

      const { data: sportRow } = await adminClient
        .from("sports")
        .select("sport_id")
        .eq("class_id", classRow.class_id)
        .ilike("name", (athlete.sportName ?? "").trim())
        .maybeSingle();
      if (!sportRow) throw new Error("The sport was not found in the selected class.");

      let { data: groupRow } = await adminClient
        .from("groups")
        .select("group_id")
        .eq("coach_id", authData.user.id)
        .eq("sport_id", sportRow.sport_id)
        .limit(1)
        .maybeSingle();
      if (!groupRow) {
        const fallback = await adminClient
          .from("groups")
          .select("group_id")
          .eq("coach_id", authData.user.id)
          .eq("class_id", classRow.class_id)
          .limit(1)
          .maybeSingle();
        groupRow = fallback.data;
      }
      if (!groupRow) throw new Error("No group exists for this class and sport.");

      const { data: created, error: createError } = await adminClient.auth.admin.createUser({
        email: safeEmail,
        password: athlete.password,
        email_confirm: true,
        user_metadata: { first_name: athlete.firstName, last_name: athlete.lastName },
      });
      if (createError || !created.user) throw new Error(createError?.message ?? "Could not create the athlete account.");
      const athleteId = created.user.id;

      try {
        const { error: userError } = await adminClient.from("user").insert({
          user_id: athleteId,
          first_name: athlete.firstName.trim(),
          middle_initial: athlete.middleInitial?.trim() || null,
          last_name: athlete.lastName.trim(),
          is_coach: false,
        });
        if (userError) throw userError;

        const { error: organizationError } = await adminClient.from("user_in_organization").insert({
          user_id: athleteId,
          organization_id: classRow.organization_id,
        });
        if (organizationError) throw organizationError;

        const { error: classError } = await adminClient.from("class_students").insert({
          class_id: classRow.class_id,
          student_id: athleteId,
        });
        if (classError) throw classError;

        const { error: groupError } = await adminClient.from("user_in_group").insert({
          user_id: athleteId,
          group_id: groupRow.group_id,
        });
        if (groupError) throw groupError;

        const exercises = await adminClient
          .from("exercise")
          .select("exercise_id, name")
          .in("exercise_id", Object.values(profileLiftIds));
        if (exercises.error) throw exercises.error;
        const exerciseIds = new Set((exercises.data ?? []).map((item: { exercise_id: string }) => item.exercise_id));
        const squatId = profileLiftIds.backSquat;
        const benchId = profileLiftIds.benchPress;
        const deadliftId = profileLiftIds.deadlift;
        if (!exerciseIds.has(squatId) || !exerciseIds.has(benchId) || !exerciseIds.has(deadliftId))
          throw new Error("The three required exercises are not configured.");

        for (const [exerciseId, value] of [[squatId, athlete.backSquat], [benchId, athlete.benchPress], [deadliftId, athlete.deadlift]]) {
          const { error: prError } = await callerClient.rpc("coach_lb_save", {
            p_class_id: classRow.class_id,
            p_group_id: groupRow.group_id,
            p_athlete_id: athleteId,
            p_exercise_id: exerciseId,
            p_action: "new_pr",
            p_value: value,
            p_pr_body_weight: athlete.bodyWeight,
          });
          if (prError) throw prError;
        }

        const { error: weightError } = await callerClient.rpc("coach_lb_save", {
          p_class_id: classRow.class_id,
          p_group_id: groupRow.group_id,
          p_athlete_id: athleteId,
          p_exercise_id: squatId,
          p_action: "current_weight",
          p_value: athlete.bodyWeight,
          p_pr_body_weight: null,
        });
        if (weightError) throw weightError;

        results.push({ email: safeEmail, success: true });
      } catch (error) {
        await adminClient.from("prs").delete().eq("user_id", athleteId);
        await adminClient.from("user_in_group").delete().eq("user_id", athleteId);
        await adminClient.from("class_students").delete().eq("student_id", athleteId);
        await adminClient.from("user_in_organization").delete().eq("user_id", athleteId);
        await adminClient.from("user").delete().eq("user_id", athleteId);
        await adminClient.auth.admin.deleteUser(athleteId);
        throw error;
      }
    } catch (error) {
      results.push({ email: safeEmail, success: false, error: safeErrorMessage(error) });
    }
  }
  return json({ results });
});
