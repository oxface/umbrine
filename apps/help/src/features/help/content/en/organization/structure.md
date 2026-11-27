# Manage organizational structure and unit leads

Maintain departments, business units and work locations, and see who leads each unit.

## Import structure from CSV {#import}

In **Structure**, select **Import structure from CSV** and download the template. Include a stable
source key, a kind (`BusinessUnit`, `Department`, or `Location`), and a name. Use an imported unit's
source key as the parent of a department or business unit, or leave it blank for a root unit. Put
new parent rows before their children. Locations have no parent.

Preview all rows and correct any errors before applying. Reuse a source key to update the name or
parent of a previously imported active definition. Omitted definitions stay as they are. Each
applied change appears in the organization's History.

## Add or move a unit {#units}

Open your organization in **Organization → Structure → Organizational units**. Active members
can view the structure. Use **Manage organization structure** to make changes.

1. Choose **Add unit**, select **Department** or **Business unit**, and enter the name.
2. Select an optional parent and choose **Save**. Either type can sit at the top level or under
   another unit. For example, the Consulting business unit can contain the Engineering department.
3. Open a unit's **General** tab to rename it or choose a different parent. Its parent can't
   be one of its descendants.

Use **Structure tree** to expand a branch, see the current lead or vacancy, and open a unit's
details. Use the table and its status filter to find active and archived definitions.

## See who works in a unit {#unit-people}

Open the unit and choose **People** to see current affiliations and direct managers. A manager
can belong to another unit. Select either name to open **Managers** in Personnel. This tab
requires permission to view Personnel profiles. Use **Unit leads** for the unit's lead schedule.

## Add a work location {#locations}

Choose **Locations → Add location**, enter the name, and save. Locations are listed separately
from the unit hierarchy. Personnel staff can use them when recording
[dated work locations](/personnel/affiliations).

## Schedule a lead or handover {#leads}

1. Open a unit and choose **Unit leads → Schedule lead**. This requires
   **Assign organizational unit leads**.
2. Choose an eligible recorded Personnel profile. If the profile has a linked account, that
   account must be an active member. Add a title such as Department Manager if useful.
3. Enter the first day and an optional last day, then choose **Save assignment**.

The organization calendar determines today's date. Only one person can lead a unit on a given
day. A handover ends the earlier assignment the day before the successor starts. Use
**End assignment** to set the current lead's last day. Cancelling a planned handover can restore
the earlier assignment if the rest of the schedule allows it. Cancel a dependent later
handover first. The title and the assignment record accountability for the unit. Workflow
approval and technical access are granted separately.

## Archive a definition {#archive}

Open the definition and choose **Archive**. First move or archive active child units, resolve
current or scheduled lead assignments, and ask an authorized Personnel maintainer to resolve
current or scheduled [affiliations](/personnel/affiliations#help-retirement). Historical
records continue to show the archived definition. Archived definitions are unavailable for
new selections.

For a department that owns customer accounts or projects, ask a Projects catalogue manager to
[transfer each owner](/projects/setup#help-ownership) before you archive it. With Projects
catalogue access, the archive message names the affected records, up to five per type at a time.
This applies to internal projects as well as customer projects.
