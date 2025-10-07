namespace Library
{
    public enum Role
    {
        Approver,
        Requester,
        Both
    }

    public enum Status
    {
        Approved,
        Rejected,
        Pending,
        Closed,
        Expired,
        Cancelled
    }

    public enum Destination
    {
        INET,
        SGEMS,
        OSN,
        OPSIKC2ICS,
        WOG,
        Others
    }

    public enum SecurityClassification
    {
        OfficialOpen,
        Restricted,
        Confidential,
        Secret,
        OfficialClosed
    }

    public enum Noon
    {
        AM,
        PM
    }

    public enum AODropdownType
    {
        NEW,
        OLD
    }

    public enum VIPLevel
    {
        VIP,
        VVIP
    }

    public enum AOListMode
    {
        ON,
        OFF
    }   

    public enum Network
    {
        OSN,
        SNET
    }

    public enum CertType
    {
        GE,
        NR
    }

    public enum Folder
    {
        Approver,
        Requester,
        AS,
        VVIP
    }

    public enum PersonalData
    {
        No,
        YesPD,
        YesPDSensitive
    }
    public enum HashAlgoEnum
    {
        MD5,
        SHA256
    }
}