-- ClickHouse Cloud (europe-west2) schema for the real-time insights read-plane.
-- Deployed as a shared cluster; Cloud Dataflow writes raw events; a Materialized
-- View maintains the hourly rollup served by /ad/{campaignID}/* GET APIs.

CREATE DATABASE IF NOT EXISTS retail_media;

-- Raw events (clicks, impressions, basket adds) written by Dataflow attribution jobs.
CREATE TABLE IF NOT EXISTS retail_media.ad_events_raw
(
    event_id      UUID,
    tenant_id     LowCardinality(String),
    campaign_id   String,
    user_id       String,
    session_id    String,
    product_id    String,
    event_type    Enum8('impression' = 1, 'click' = 2, 'click_to_basket' = 3),
    event_time    DateTime64(3, 'UTC'),
    ingest_time   DateTime64(3, 'UTC') DEFAULT now64(3),
    country_code  LowCardinality(String),
    device_type   LowCardinality(String),
    placement_id  String,
    click_event_id Nullable(UUID),
    quantity      UInt16 DEFAULT 1,
    unit_price    Nullable(Decimal(12, 4)),
    currency_code LowCardinality(String)
)
ENGINE = MergeTree
PARTITION BY (tenant_id, campaign_id, toYYYYMMDD(event_time))
ORDER BY (tenant_id, campaign_id, event_time, event_id)
TTL toDateTime(event_time) + INTERVAL 90 DAY;

-- Hourly rollup consumed by the Insights GET APIs.
CREATE TABLE IF NOT EXISTS retail_media.campaign_metrics_hourly
(
    tenant_id    LowCardinality(String),
    campaign_id  String,
    event_time   DateTime('UTC'),
    impressions  UInt64,
    clicks       UInt64,
    basket_adds  UInt64
)
ENGINE = SummingMergeTree
PARTITION BY (tenant_id, campaign_id, toYYYYMM(event_time))
ORDER BY (tenant_id, campaign_id, event_time);

CREATE MATERIALIZED VIEW IF NOT EXISTS retail_media.mv_campaign_metrics_hourly
TO retail_media.campaign_metrics_hourly
AS
SELECT
    tenant_id,
    campaign_id,
    toStartOfHour(event_time) AS event_time,
    countIf(event_type = 'impression')      AS impressions,
    countIf(event_type = 'click')           AS clicks,
    countIf(event_type = 'click_to_basket') AS basket_adds
FROM retail_media.ad_events_raw
GROUP BY tenant_id, campaign_id, event_time;
