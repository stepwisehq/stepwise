# Retrospective

Feature service-registration methods can compose System.Text.Json polymorphism
without a central list of product events. Stable wire names avoid coupling deployments
to CLR names. Transport payloads should reference durable state, not duplicate it.

LISTEN/NOTIFY is suitable for refresh hints, not reliable work dispatch. Keep replay
and recovery in each feature's durable state/sync path, and retain Jobs for reliable work.

The integration factory disables all hosted services, so the transport test explicitly
starts its listener and feature relay. Reuse application database registration in
secondary providers: a plain UseNpgsql setup omits required vector/enum mappings.
