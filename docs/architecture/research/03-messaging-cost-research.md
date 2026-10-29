# Messaging cost research

**Evidence checked: 24 October 2026. Status: illustrative budgeting evidence supporting the [accepted Kafka preference](../adr/0007-kafka-for-messaging-and-event-streaming.md); managed provider and hosting tier remain open.** Read alongside [messaging options](03-messaging-options-research.md). Queue delivery and a retained event log provide different capabilities, so the rows below are not interchangeable configurations.

## Common workload

The scenarios publish uncompressed 1 KiB payloads uniformly over a 730-hour month. Two independent consumers each read every record once; this means two subscriptions/queues or two independent log consumers, not two workers sharing one delivery. Log-capable configurations retain seven days of history. Calculations describe a steady-state month after retention has filled, exclude record/protocol/index overhead, and assume no retries or additional replay.

| Published records/month | Average publishes/s | Payload ingress/month | Payload egress/month | Seven-day logical history |
| --- | ---: | ---: | ---: | ---: |
| 1 million | 0.38 | 1.024 GB / 0.954 GiB | 2.048 GB / 1.907 GiB | 0.236 GB / 0.219 GiB |
| 10 million | 3.81 | 10.24 GB / 9.537 GiB | 20.48 GB / 19.073 GiB | 2.357 GB / 2.195 GiB |
| 100 million | 38.05 | 102.40 GB / 95.367 GiB | 204.80 GB / 190.735 GiB | 23.566 GB / 21.948 GiB |

Here GB is decimal and GiB is binary. With ingress `I` GiB/month, egress is `2I` and retained logical volume `S = I × 168 / 730`. Burst capacity, concurrent connections and partitions still need sizing. Figures exclude taxes, support upgrades, client hosts, monitoring, cross-region/cross-zone/internet transfer, private endpoints, and optional processing/connectors. Broker data-transfer meters explicitly included below remain included. These are budgetary estimates, not live account quotes.

## Initial low-volume candidates

These are the starting price comparisons for ordinary integration events and operational jobs. Share Groups, private networking and higher availability targets are not assumed requirements. The broader tier table below is sensitivity evidence, not a minimum purchasing recommendation.

| Candidate | 1M published/month | 10M published/month | Practical boundary |
| --- | ---: | ---: | --- |
| Confluent Basic, one free eCKU, 1× published base-rate model | **$0.20** | **$1.96** | Payload-only illustration; 99.5% SLA/single-zone, tight client/partition limits; actual regional bill unquoted |
| Azure Service Bus Standard, West Europe | **$9.81** | **$39.41** | 5M / 50M modeled operations; queue/topic delivery with automatic zonal redundancy; no historical log |
| CloudAMQP RabbitMQ Big Bunny, three nodes | **$297 plan reference** | **$297 plan reference** | Replicated queues plus Streams; Multi-AZ reference; exact Azure plan/storage/transfer quote unverified |

The $50 single-node RabbitMQ plan is a cheaper managed option when node redundancy is deliberately unnecessary; it is not the replicated production baseline. These configurations have different availability and replay properties. Basic can run ordinary consumer groups and worker logic; the absence of Share Groups alone does not require an Enterprise upgrade.

## Monthly reference comparison

| Service and priced configuration | 10M published | 100M published | Capability / quote boundary |
| --- | ---: | ---: | --- |
| Azure Service Bus Standard, West Europe | **$39.41** | **$279.41** | Two PeekLock subscriptions; no consumed-event history/replay |
| Azure Service Bus Premium, West Europe, one MU | **$677.08** | **$677.08** | Dedicated queue/topic capacity reference; sizing unvalidated; no retained historical log |
| Azure Event Hubs Standard, West Europe, one TU, native AMQP | **$22.18** | **$24.70** | Seven-day log and two consumer groups; no Service Bus work-queue parity |
| Azure Event Hubs Premium, West Europe, one PU | **$975.28** | **$975.28** | Capacity reference; not required by this uniform workload alone |
| Confluent Cloud Basic, one eCKU, published base-rate model | **$1.96** | **$19.57** | Classic log consumers only; no Share Groups; regional quote unverified |
| Confluent Cloud Standard, one eCKU, published base-rate model | **$549.46** | **$567.07** | Classic log consumers only; no Share Groups; regional quote unverified |
| Confluent Cloud Enterprise, one eCKU, upper published rates | **$1,644.46** | **$1,662.07** | Share Groups eligible; stable .NET support and regional quote unverified |
| CloudAMQP RabbitMQ single-node Sassy Squirrel | **$50 plan reference** | **$50 plan reference** | No node redundancy; retained-stream capacity and exact regional total unquoted |
| CloudAMQP RabbitMQ three-node Big Bunny | **$297 plan reference** | **$297 plan reference** | Multi-AZ entry reference; retained-stream capacity and exact regional total unquoted |

## Rates, formulas and limits

### Azure Service Bus

[West Europe USD Retail Prices API](https://prices.azure.com/api/retail/prices?%24filter=serviceName%20eq%20%27Service%20Bus%27%20and%20armRegionName%20eq%20%27westeurope%27%20and%20priceType%20eq%20%27Consumption%27&currencyCode=USD) returned Standard base **$0.013441/hour**; the first **13M operations** are included, then **$0.80/M** through 100M, **$0.50/M** through 2,500M, and **$0.20/M** thereafter. Premium is **$0.9275/MU-hour**. The API also lists a $10/month base representation; use the hourly meter once, not both. Standard's base is [per Azure subscription](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-faq#pricing); this model assumes no other workload uses its included allowance.

The [operations definition](https://azure.microsoft.com/en-us/pricing/details/service-bus/#faq) counts a send, receive and settlement separately for messages up to 64 KB; locked receive plus completion costs two operations. This unbatched PeekLock model therefore uses `N × (1 send + 2 receives + 2 completes) = 5N`: **50M / 500M operations**. Formula: `730 × 0.013441 + 0.80 × min(max(O−13,0),87) + 0.50 × max(O−100,0)`, where `O` is millions of operations for these scenarios. Premium is `730 × 0.9275`. Batching, empty receives, retries, lock renewals and management/session calls change measured usage. The first 1,000 brokered connections are included in Standard; assume fewer here. Premium messaging units multiply by namespace partitions when applicable. [Pricing and billing rules](https://azure.microsoft.com/en-us/pricing/details/service-bus/)

Service Bus stores pending deliveries within its quotas, rather than retaining an independently replayable log after completion; [storage has no separate charge](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-faq#pricing). An additional historical-event store would require its own estimate.

Standard already includes topics, sessions, scheduling, transactions and duplicate detection. Its [managed identity and Entra RBAC authentication](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-managed-service-identity) can use the public TLS endpoint: **inference**, this is sufficient for an initial deployment that does not require private network access. [Private endpoints require Premium](https://learn.microsoft.com/en-us/azure/service-bus-messaging/network-security). Standard uses shared capacity with less predictable throughput than Premium; the 1 KiB fixture is well below its 256 KB message limit. [Tier differences](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-premium-messaging)

Microsoft now documents [automatic zone redundancy in every tier](https://learn.microsoft.com/en-us/azure/reliability/reliability-service-bus), at no extra charge in supported regions. Premium is therefore not needed just for AZ resilience. Native cross-region Geo-Replication/Geo-DR remain Premium features; Standard has no built-in multiregion recovery or message backup/restore. Regional replication is not historical replay.

### Azure Event Hubs

[West Europe USD Retail Prices API](https://prices.azure.com/api/retail/prices?%24filter=serviceName%20eq%20%27Event%20Hubs%27%20and%20armRegionName%20eq%20%27westeurope%27%20and%20priceType%20eq%20%27Consumption%27&currencyCode=USD) returned **$0.03/TU-hour**, **$0.028/M ingress events**, and Premium **$1.336/PU-hour**. Standard formula: `730 × 0.03 + (N / 1M) × 0.028`; Premium: `730 × 1.336`. Egress is within purchased throughput, not another per-event ingress charge. One TU permits 1 MB/s ingress, 1,000 ingress events/s, 2 MB/s egress and 84 GB storage. The modeled averages and seven-day payload volume fit that allowance; headers and bursts are additional. Standard supports seven days; Capture is separate and excluded. [Official pricing rules](https://azure.microsoft.com/en-us/pricing/details/event-hubs/) and [retention/storage billing](https://learn.microsoft.com/en-us/azure/event-hubs/event-hubs-faq#pricing).

The Standard row uses native AMQP. The API also contains a legacy `Standard Kafka Endpoint` meter at $0.09/hour; current applicability was not established, so the row is **not a verified Kafka-endpoint quote**. Kafka protocol support does not establish Share Group or work-queue feature parity.

### Confluent Cloud

[Published USD prices](https://www.confluent.io/pricing/) list Basic's first eCKU free, subsequent eCKUs **$0.14/hour**; Standard **$0.75/eCKU-hour**; Enterprise **$1.75–2.25/eCKU-hour**. Basic transfer is **$0.05/GiB**; Standard **$0.035–0.050**, Enterprise **$0.020–0.050**; storage is **$0.08/GiB-month**. The model uses $0.05 transfer and $2.25 Enterprise capacity as explicit upper published reference rates, with a **1× regional multiplier assumption**, not a West Europe price guarantee. Lower-rate eligibility and the actual regional multiplier remain unquoted. Dedicated pricing is **unquoted**, rather than inferred from eCKU prices.

[Billing documentation](https://docs.confluent.io/cloud/current/billing/billing-dimensions.html) specifies binary GB and storage after replication, typically three copies. Formula: `730 × eCKU rate + 3I × 0.05 + 3S × 0.08`, with Basic's first capacity unit free. Basic's [single-eCKU bounds](https://docs.confluent.io/cloud/current/clusters/cluster-types.html#ecku-cku-comparison) are **30 leader partitions, 20 total broker connections, 100 requests/s, 5 MB/s ingress and 15 MB/s egress**. Connections are not a count of application processes. Batch and measure the actual client topology: low message volume alone does not prove one eCKU is sufficient. Each additional continuously active Basic eCKU adds `730 × $0.14 = $102.20/month` at published base rates: at 10M, two/three eCKUs become **$104.16 / $206.36**, before regional/other additions.

The first free eCKU appears in the ordinary Basic rate table, separately from the [30-day/$400 trial](https://docs.confluent.io/cloud/current/billing/billing-faq.html#free-trial); no expiry is stated for that rate. Public evidence did not resolve whether the free-unit allowance is per cluster or organization, nor Azure West Europe's multiplier. The model assumes one Basic cluster, not free capacity across multiple clusters. This is a current price model, not a permanent-price promise.

Basic is replicated, but its [quick start specifies single-zone availability](https://docs.confluent.io/cloud/current/get-started/index.html) and its [SLA is 99.5%](https://docs.confluent.io/cloud/current/clusters/cluster-types.html#uptime-service-level-agreement-options). Three copies do not imply three AZs. Basic has public networking and Kafka ACLs; [private networking and OAuth have higher-tier requirements](https://docs.confluent.io/cloud/current/get-started/regions.html). Accepting those boundaries makes Basic a plausible inexpensive candidate, not equivalent resilience to a three-zone RabbitMQ cluster or zonally redundant Service Bus. If 99.99% Kafka availability becomes required, Standard needs two eCKUs: **$1,095/month capacity alone** at the published base rate.

The active minimum is **one eCKU**, or **two for a 99.99% SLA**, for Standard/Enterprise. Retaining topics prevents zero consumption: billing reaches zero only with no partitions/topics and no other billable capacity consumption. Thus the advertised ~$385/$895 starting figures, which assume 70% activity, are unsuitable floors for a continuously retained log. [Minimums](https://docs.confluent.io/cloud/current/clusters/cluster-types.html#minimum-maximum-ecku-requirements) and [zero-consumption definition](https://docs.confluent.io/cloud/current/billing/billing-dimensions.html#ecku).

Basic, Standard, Enterprise and Dedicated are [available in Azure West Europe; Enterprise requires private networking](https://docs.confluent.io/cloud/current/get-started/regions.html). Confluent's [current Share Group guide](https://docs.confluent.io/cloud/current/client-apps/share-consumers.html) restricts them to Enterprise/Dedicated and documents Java support; newer announcements also report Python preview, as recorded in the [client-support qualification](03-messaging-options-research.md#kafka-shared-queues-and-coordination). Stable .NET support is unverified. Basic's low price therefore cannot substantiate a hosted Kafka solution with all the contemplated Share Group capabilities. Operational jobs using ordinary consumer groups remain possible, with their own worker/retry design. Enterprise's private-network infrastructure charges are excluded here.

### CloudAMQP RabbitMQ

[Public plans](https://www.cloudamqp.com/plans/) list **$50/month** Sassy Squirrel single node, **$99/month** Big Bunny single node, and **$297/month** Big Bunny three-node Multi-AZ. Sassy has no three-node configuration. These are generic plan references; Azure West Europe is supported, but a region-specific provisioned quote was not obtained. There is no per-published-record charge on these dedicated plan references. The repeated scenario figures mean fixed plan charges, not validated capacity.

Seven-day history requires a RabbitMQ Stream, separately from acknowledged queue deliveries; CloudAMQP supports the [Stream plugin on dedicated instances](https://www.cloudamqp.com/docs/cloudamqp-plugins/). **The retained-stream total remains unquoted**: verify included RabbitMQ disk, per-node replicas, overhead, free-space headroom and burst capacity. The 100M scenario needs at least 23.566 GB logical payload before those additions. The public storage figures for LavinMQ plans are not RabbitMQ plan guarantees.

For the replicated baseline, use quorum queues for jobs and Streams for history, with replicas on the three nodes. CloudAMQP documents [Azure availability-zone support for clusters created since 21 December 2022](https://www.cloudamqp.com/blog/reasons-you-should-switch-to-quorum-queues.html). Its public catalogue lists West Europe, but region/plan provisioning was not exercised and the account catalogue API requires authentication. Confirm the three-node placement and included disk in the actual quote. Automatic [definitions backups](https://www.cloudamqp.com/docs/cloudamqp-definitions/) exclude messages; node replication is not a message backup.

Optional private networking is **$99/month**; extra disk lists **$0.35/GB-month**, in 25/50/100/250/500/1,000/2,000 GB increments. Verify allocation and replica billing before adding them. Transfer is subject to fair use: the free allowance equals 30% of monthly team spend, with possible subsequent overage charges. [Plans, add-ons and transfer terms](https://www.cloudamqp.com/plans/)
