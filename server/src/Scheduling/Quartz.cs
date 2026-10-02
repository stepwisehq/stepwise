using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace StepWise.Data.Models.Quartz;

[Index(nameof(requests_recovery))]
[PrimaryKey(nameof(sched_name), nameof(job_name), nameof(job_group))]
[Table("qrtz_job_details")]
public class JobDetail {
    public required string sched_name { get; set; }
    public required string job_name { get; set; }
    public required string job_group { get; set; }
    public string? description { get; set; }
    public required string job_class_name { get; set; }
    public required bool is_durable { get; set; }
    public required bool is_nonconcurrent { get; set; }
    public required bool is_update_data { get; set; }
    public required bool requests_recovery { get; set; }
    public byte[]? job_data { get; set; }
}

[Index(nameof(next_fire_time))]
[Index(nameof(trigger_state))]
[Index(nameof(next_fire_time), nameof(trigger_state))]
[PrimaryKey(nameof(sched_name), nameof(trigger_name), nameof(trigger_group))]
[Table("qrtz_triggers")]
public class Trigger {
    public required string sched_name { get; set; }
    public required string trigger_name { get; set; }
    public required string trigger_group { get; set; }
    public required string job_name { get; set; }
    public required string job_group { get; set; }
    public string? description { get; set; }
    public long? next_fire_time { get; set; }
    public long? prev_fire_time { get; set; }
    public int? priority { get; set; }
    public required string trigger_state { get; set; }
    public required string trigger_type { get; set; }
    public required long start_time { get; set; }
    public long? end_time { get; set; }
    public string? calendar_name { get; set; }
    public short? misfire_instr { get; set; }
    public long? misfire_orig_fire_time { get; set; }
    [MaxLength(200)] public string? execution_group { get; set; }
    public byte[]? job_data { get; set; }
}

[PrimaryKey(nameof(sched_name), nameof(trigger_name), nameof(trigger_group))]
[Table("qrtz_simple_triggers")]
public class SimpleTrigger {
    public required string sched_name { get; set; }
    public required string trigger_name { get; set; }
    public required string trigger_group { get; set; }
    public required long repeat_count { get; set; }
    public required long repeat_interval { get; set; }
    public required long times_triggered { get; set; }
}

[PrimaryKey(nameof(sched_name), nameof(trigger_name), nameof(trigger_group))]
[Table("qrtz_simprop_triggers")]
public class SimpropTrigger {
    public required string sched_name { get; set; }
    public required string trigger_name { get; set; }
    public required string trigger_group { get; set; }
    public string? str_prop_1 { get; set; }
    public string? str_prop_2 { get; set; }
    public string? str_prop_3 { get; set; }
    public int? int_prop_1 { get; set; }
    public int? int_prop_2 { get; set; }
    public long? long_prop_1 { get; set; }
    public long? long_prop_2 { get; set; }
    public decimal? dec_prop_1 { get; set; }
    public decimal? dec_prop_2 { get; set; }
    public bool? bool_prop_1 { get; set; }
    public bool? bool_prop_2 { get; set; }
    public string? time_zone_id { get; set; }
}

[PrimaryKey(nameof(sched_name), nameof(trigger_name), nameof(trigger_group))]
[Table("qrtz_cron_triggers")]
public class CronTrigger {
    public required string sched_name { get; set; }
    public required string trigger_name { get; set; }
    public required string trigger_group { get; set; }
    public required string cron_expression { get; set; }
    public string? time_zone_id { get; set; }
}

[PrimaryKey(nameof(sched_name), nameof(trigger_name), nameof(trigger_group))]
[Table("qrtz_blob_triggers")]
public class BlobTrigger {
    public required string sched_name { get; set; }
    public required string trigger_name { get; set; }
    public required string trigger_group { get; set; }
    public byte[]? blob_data { get; set; }
}

[PrimaryKey(nameof(sched_name), nameof(calendar_name))]
[Table("qrtz_calendars")]
public class QuartzCalendar {
    public required string sched_name { get; set; }
    public required string calendar_name { get; set; }
    public required byte[] calendar { get; set; }
}

[PrimaryKey(nameof(sched_name), nameof(trigger_group))]
[Table("qrtz_paused_trigger_grps")]
public class PausedTriggerGroup {
    public required string sched_name { get; set; }
    public required string trigger_group { get; set; }
}

[Index(nameof(trigger_name))]
[Index(nameof(trigger_group))]
[Index(nameof(sched_name), nameof(trigger_name), nameof(trigger_group))]
[Index(nameof(instance_name))]
[Index(nameof(job_name))]
[Index(nameof(job_group))]
[Index(nameof(requests_recovery))]
[PrimaryKey(nameof(sched_name), nameof(entry_id))]
[Table("qrtz_fired_triggers")]
public class FiredTrigger {
    public required string sched_name { get; set; }
    public required string entry_id { get; set; }
    public required string trigger_name { get; set; }
    public required string trigger_group { get; set; }
    public required string instance_name { get; set; }
    public required long fired_time { get; set; }
    public required long sched_time { get; set; }
    public required int priority { get; set; }
    public required string state { get; set; }
    public string? job_name { get; set; }
    public string? job_group { get; set; }
    public required bool is_nonconcurrent { get; set; }
    public bool? requests_recovery { get; set; }
    [MaxLength(200)] public string? execution_group { get; set; }
}

[PrimaryKey(nameof(sched_name), nameof(instance_name))]
[Table("qrtz_scheduler_state")]
public class SchedulerState {
    public required string sched_name { get; set; }
    public required string instance_name { get; set; }
    public required long last_checkin_time { get; set; }
    public required long checkin_interval { get; set; }
}

[PrimaryKey(nameof(sched_name), nameof(lock_name))]
[Table("qrtz_locks")]
public class Lock {
    public required string sched_name { get; set; }
    public required string lock_name { get; set; }
}