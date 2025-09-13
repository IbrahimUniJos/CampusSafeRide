# Campus Safe Ride - Requirements Specification

## Table of Contents
1. [Introduction](#1-introduction)
2. [System Overview](#2-system-overview)
3. [System Actors](#3-system-actors)
4. [Functional Requirements](#4-functional-requirements)
5. [Non-Functional Requirements](#5-non-functional-requirements)
6. [System Constraints](#6-system-constraints)
7. [Assumptions](#7-assumptions)
8. [System Models](#8-system-models)

---

## 1. Introduction

The Campus Safe Ride system is a comprehensive ride-tracking and safety application designed specifically for the University of Jos campus transportation system. The system aims to enhance student safety, improve accountability of commercial tricycle (Keke) drivers, and provide university administration with better oversight of campus transportation activities.

### 1.1 Purpose
- Provide a secure and reliable ride-tracking system for campus transportation
- Enable real-time monitoring of student rides for safety purposes
- Create accountability mechanisms for drivers operating within campus
- Facilitate incident reporting and resolution processes
- Generate analytics for transportation management decisions

### 1.2 Scope
The system covers ride logging, user management, incident reporting, and administrative oversight for the University of Jos campus transportation network.

---

## 2. System Overview

The Campus Safe Ride system operates as a multi-platform mobile application built using .NET MAUI with Firebase backend services. The system supports three primary user types with role-based access controls and provides real-time ride tracking through QR code/NFC technology.

### 2.1 Key Features
- **Multi-platform Support**: Available on Android and iOS devices
- **Real-time Ride Tracking**: QR/NFC-based ride logging system
- **Comprehensive User Management**: Role-based access for students, drivers, and administrators
- **Incident Reporting**: Structured reporting system for safety concerns
- **Administrative Dashboard**: Analytics and management tools for university staff
- **Security Controls**: Encrypted data transmission and secure authentication

---

## 3. System Actors

### 3.1 Primary Actors
- **Student (Passenger)**: University students using campus transportation
- **Driver**: Licensed tricycle operators registered with the university
- **Administrator**: University staff responsible for transportation oversight

### 3.2 Secondary Actors
- **Firebase Backend**: Cloud services providing data storage and authentication
- **University Transport Unit**: Administrative body overseeing driver registration

---

## 4. Functional Requirements

### 4.1 Student (Passenger) Requirements

#### 4.1.1 Profile Data Captured

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| **Full Name** | String | Yes | Student's complete legal name |
| **Matriculation/Registration Number** | String | Yes | Unique university identifier |
| **Department & Faculty** | String | Yes | Academic department and faculty |
| **Phone Number** | String | Yes | Active mobile number |
| **Email Address** | String | Yes | Preferably institutional email |
| **Profile Photo** | Image | No | Optional profile picture |
| **Password** | String | Yes | Secure authentication password |

#### 4.1.2 Functional Capabilities

##### Authentication & Profile Management
- **REQ-STU-001**: Students must register using their matriculation number and provide all required profile information
- **REQ-STU-002**: Students must authenticate using matriculation number and password
- **REQ-STU-003**: Students can update their profile information (excluding matriculation number)
- **REQ-STU-004**: Students can change their password through a secure process

##### Ride Management
- **REQ-STU-005**: Students must scan driver's QR code or use NFC to initiate ride logging
- **REQ-STU-006**: System must automatically record ride details upon successful scan
- **REQ-STU-007**: Students can view their complete ride history with the following details:
  - Date and time of ride
  - Driver identification
  - Vehicle identification/plate number
  - Route information (if available)

##### Incident Reporting
- **REQ-STU-008**: Students can submit incident reports with the following information:
  - Associated ride ID
  - Incident type (dropdown selection)
  - Detailed description
  - Optional photo evidence
- **REQ-STU-009**: Students can track the status of their submitted reports
- **REQ-STU-010**: Students receive notifications on report status updates

#### 4.1.3 Usage Scenarios

**Scenario 1: Normal Ride Logging**
```
Given: Student is boarding a registered Keke
When: Student scans the driver's QR code
Then: Ride is automatically logged with timestamp and driver details
And: Student receives confirmation of successful ride log
```

**Scenario 2: Incident Reporting**
```
Given: Student experienced an incident during a ride
When: Student submits a report with ride ID and incident details
Then: Report is created with pending status
And: Admin receives notification for review
And: Student receives confirmation of report submission
```

### 4.2 Driver Requirements

#### 4.2.1 Profile Data Captured

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| **Full Name** | String | Yes | Driver's complete legal name |
| **Driver ID** | String | Yes | Unique ID issued by University Transport Unit |
| **Phone Number** | String | Yes | Active mobile contact number |
| **National ID/Driver's License Number** | String | Yes | Government-issued identification |
| **Assigned Keke ID/Plate Number** | String | Yes | Vehicle identification number |
| **Profile Photo** | Image | Yes | Mandatory driver identification photo |
| **Password** | String | Yes | Secure authentication password |
| **Status** | Enum | Yes | Active/Disabled (controlled by admin) |

#### 4.2.2 Functional Capabilities

##### Authentication & Profile Management
- **REQ-DRV-001**: Drivers must be registered by university administrators before system access
- **REQ-DRV-002**: Drivers authenticate using their unique Driver ID and password
- **REQ-DRV-003**: Drivers can update contact details and password
- **REQ-DRV-004**: Driver accounts can be activated/deactivated by administrators

##### Ride Management
- **REQ-DRV-005**: Drivers can generate QR codes for passenger scanning
- **REQ-DRV-006**: Drivers can enable NFC functionality for ride logging
- **REQ-DRV-007**: Drivers can view their ride history including:
  - Student name (anonymized if required)
  - Matriculation number
  - Ride timestamp
  - Route information

##### Feedback & Reports
- **REQ-DRV-008**: Drivers can view feedback and reports submitted about their service
- **REQ-DRV-009**: Drivers receive notifications about new reports
- **REQ-DRV-010**: Drivers can respond to reports through the system

#### 4.2.3 Usage Scenarios

**Scenario 1: QR Code Generation**
```
Given: Driver is ready to accept passengers
When: Driver activates QR code generation
Then: Unique QR code is displayed for passenger scanning
And: QR code remains active for the session duration
```

**Scenario 2: Account Suspension**
```
Given: Admin determines driver misconduct from student reports
When: Admin disables driver account
Then: Driver loses access to system functionality
And: Driver receives notification of account suspension
And: Passengers cannot scan driver's QR code
```

### 4.3 Administrator Requirements

#### 4.3.1 Profile Data Captured

| Field | Type | Required | Description |
|-------|------|----------|-------------|
| **Full Name** | String | Yes | Administrator's complete name |
| **Admin ID** | String | Yes | Unique administrative identifier |
| **Designation/Role** | String | Yes | Official title (e.g., Transport Officer) |
| **Phone Number** | String | Yes | Official contact number |
| **Email Address** | String | Yes | Official email address |
| **Password** | String | Yes | Secure authentication password |
| **Access Level** | Enum | Yes | Super Admin/Moderator/Security Staff |

#### 4.3.2 Functional Capabilities

##### Authentication & Access Control
- **REQ-ADM-001**: Administrators authenticate using Admin ID and password
- **REQ-ADM-002**: System enforces role-based access controls based on access level
- **REQ-ADM-003**: Administrators can manage their own profile information
- **REQ-ADM-004**: Super Admins can create and manage other administrator accounts

##### Student Account Management
- **REQ-ADM-005**: Administrators can view all student profiles and account details
- **REQ-ADM-006**: Administrators can verify student registrations
- **REQ-ADM-007**: Administrators can suspend or reactivate student accounts
- **REQ-ADM-008**: Administrators can reset student passwords upon request

##### Driver Management
- **REQ-ADM-009**: Administrators can register new drivers with complete profile information
- **REQ-ADM-010**: Administrators can approve or reject driver applications
- **REQ-ADM-011**: Administrators can assign or reassign Keke IDs to drivers
- **REQ-ADM-012**: Administrators can activate or deactivate driver accounts
- **REQ-ADM-013**: Administrators can update driver information

##### Report Management
- **REQ-ADM-014**: Administrators can view all incident reports with filtering capabilities
- **REQ-ADM-015**: Administrators can update report status (pending/under review/resolved)
- **REQ-ADM-016**: Administrators can add resolution notes to reports
- **REQ-ADM-017**: Administrators receive real-time notifications for new reports

##### Monitoring & Analytics
- **REQ-ADM-018**: Administrators can access comprehensive ride history logs
- **REQ-ADM-019**: Administrators can filter ride data by:
  - Date range
  - Matriculation number
  - Driver ID
  - Vehicle ID
- **REQ-ADM-020**: Administrators can generate statistical reports including:
  - Active driver counts
  - Total ride numbers
  - Incident trends
  - Driver performance metrics

##### Security Controls
- **REQ-ADM-021**: Administrators can perform bulk password resets
- **REQ-ADM-022**: Administrators can suspend accounts based on security concerns
- **REQ-ADM-023**: Administrators can audit user activity logs
- **REQ-ADM-024**: Administrators can export data for external analysis

#### 4.3.3 Usage Scenarios

**Scenario 1: Harassment Report Resolution**
```
Given: Student reports driver harassment with ride details
When: Admin reviews the report and supporting evidence
Then: Admin can disable the driver's account immediately
And: Admin records resolution actions in the system
And: Student receives notification of resolution
```

**Scenario 2: Incident Investigation**
```
Given: Admin needs to investigate a theft report
When: Admin filters ride logs by specific date and location
Then: System displays all relevant ride data
And: Admin can identify potential witnesses and patterns
And: Admin can generate investigation report
```

**Scenario 3: Performance Analytics**
```
Given: Admin wants to review monthly driver performance
When: Admin generates statistical report for the period
Then: System displays drivers with highest complaint ratios
And: Admin can identify trends and training needs
And: Admin can take appropriate administrative actions
```

---

## 5. Non-Functional Requirements

### 5.1 Performance Requirements

| Requirement ID | Description | Target Metric |
|----------------|-------------|---------------|
| **NFR-PERF-001** | Ride logging completion time | ? 3 seconds |
| **NFR-PERF-002** | User authentication response time | ? 2 seconds |
| **NFR-PERF-003** | Report submission processing time | ? 5 seconds |
| **NFR-PERF-004** | Dashboard data loading time | ? 4 seconds |
| **NFR-PERF-005** | Concurrent user support | 1,000+ simultaneous users |

### 5.2 Reliability Requirements

| Requirement ID | Description | Target Metric |
|----------------|-------------|---------------|
| **NFR-REL-001** | System uptime availability | 99.5% minimum |
| **NFR-REL-002** | Data backup frequency | Every 24 hours |
| **NFR-REL-003** | System recovery time | ? 4 hours |
| **NFR-REL-004** | Data integrity assurance | 99.99% accuracy |

### 5.3 Scalability Requirements

| Requirement ID | Description | Target Metric |
|----------------|-------------|---------------|
| **NFR-SCAL-001** | User base expansion capacity | 10,000+ registered users |
| **NFR-SCAL-002** | Multi-campus deployment support | Unlimited campus locations |
| **NFR-SCAL-003** | Database growth accommodation | 10GB+ data storage |
| **NFR-SCAL-004** | Geographic distribution support | Multiple time zones |

### 5.4 Security Requirements

| Requirement ID | Description | Implementation |
|----------------|-------------|----------------|
| **NFR-SEC-001** | Data encryption in transit | TLS 1.3 minimum |
| **NFR-SEC-002** | Data encryption at rest | AES-256 encryption |
| **NFR-SEC-003** | Password security standards | Minimum 8 characters, complexity rules |
| **NFR-SEC-004** | Role-based access control | Granular permission system |
| **NFR-SEC-005** | Audit trail maintenance | Complete activity logging |
| **NFR-SEC-006** | Session management | Automatic timeout after inactivity |

### 5.5 Usability Requirements

| Requirement ID | Description | Standard |
|----------------|-------------|----------|
| **NFR-USA-001** | Mobile interface simplicity | Maximum 3 taps for common actions |
| **NFR-USA-002** | Administrative dashboard usability | Intuitive navigation structure |
| **NFR-USA-003** | Accessibility compliance | WCAG 2.1 AA standards |
| **NFR-USA-004** | Multi-language support | English and local languages |
| **NFR-USA-005** | Offline functionality | Basic operations without internet |

### 5.6 Portability Requirements

| Requirement ID | Description | Platform Support |
|----------------|-------------|------------------|
| **NFR-PORT-001** | Android platform support | Android 8.0+ (API level 26+) |
| **NFR-PORT-002** | iOS platform support | iOS 13.0+ |
| **NFR-PORT-003** | Cross-platform consistency | Identical functionality across platforms |
| **NFR-PORT-004** | Device compatibility | Phones and tablets |

---

## 6. System Constraints

### 6.1 Technical Constraints

- **CONST-TECH-001**: **Internet Connectivity Dependency**
  - System requires stable internet connection for real-time synchronization
  - Offline functionality limited to essential features only
  - Data synchronization occurs when connectivity is restored

- **CONST-TECH-002**: **Hardware Requirements**
  - QR code scanning requires device camera functionality
  - NFC capability needed for compatible devices
  - Minimum device specifications for optimal performance

- **CONST-TECH-003**: **Backend Infrastructure**
  - System relies on Firebase cloud infrastructure
  - Geographic data center limitations may affect performance
  - Third-party service dependencies create potential points of failure

### 6.2 Operational Constraints

- **CONST-OPR-001**: **Administrative Oversight**
  - Requires dedicated university staff for system administration
  - 24/7 monitoring capability needed for emergency situations
  - Regular maintenance windows required for system updates

- **CONST-OPR-002**: **Driver Registration Process**
  - Manual verification required for driver registration
  - Physical documentation needed for driver approval
  - University Transport Unit involvement mandatory

### 6.3 Regulatory Constraints

- **CONST-REG-001**: **Data Privacy Compliance**
  - Must comply with local data protection regulations
  - Student data handling requires university policy adherence
  - Consent management for data collection and processing

- **CONST-REG-002**: **University Policy Alignment**
  - System operation must align with campus transportation policies
  - Integration with existing university security protocols
  - Compliance with student safety regulations

---

## 7. Assumptions

### 7.1 User Base Assumptions

- **ASSUM-USER-001**: **Primary User Group**
  - Initially targeting University of Jos students exclusively
  - Students possess smartphones with camera and internet capabilities
  - Users have basic technical literacy for mobile app usage

- **ASSUM-USER-002**: **Driver Community**
  - All participating drivers are officially registered with the university
  - Drivers have been vetted through university security screening
  - Drivers possess smartphones capable of running the application

### 7.2 Operational Assumptions

- **ASSUM-OPR-001**: **Administrative Support**
  - University security staff will monitor the admin panel daily
  - Dedicated personnel available for system administration
  - Regular training provided for administrative users

- **ASSUM-OPR-002**: **Infrastructure Support**
  - Reliable campus internet connectivity available
  - University IT support available for technical issues
  - Backup systems in place for critical operations

### 7.3 Technical Assumptions

- **ASSUM-TECH-001**: **Platform Stability**
  - Firebase services maintain consistent availability
  - Mobile platform APIs remain stable across updates
  - Third-party dependencies continue to be supported

- **ASSUM-TECH-002**: **Security Environment**
  - University network provides adequate security
  - Mobile devices used are reasonably secure
  - Users follow basic security practices

---

## 8. System Models

### 8.1 Actor Overview

```mermaid
graph TB
    Student[Student/Passenger]
    Driver[Driver]
    Admin[Administrator]
    System[Campus Safe Ride System]
    
    Student --> System
    Driver --> System
    Admin --> System
```

### 8.2 Core Entities

#### 8.2.1 User Entity
- **Primary Key**: User ID
- **Attributes**: Name, Contact Information, Role, Status
- **Relationships**: Associated with Rides, Reports

#### 8.2.2 Driver Entity
- **Primary Key**: Driver ID
- **Attributes**: Driver Details, Vehicle Information, Status
- **Relationships**: Associated with Vehicles, Rides, Reports

#### 8.2.3 Ride Entity
- **Primary Key**: Ride ID
- **Attributes**: Timestamp, Student ID, Driver ID, Vehicle ID
- **Relationships**: Links Students and Drivers

#### 8.2.4 Report Entity
- **Primary Key**: Report ID
- **Attributes**: Incident Type, Description, Status, Resolution
- **Relationships**: Associated with Rides, Users

### 8.3 Primary Use Cases

#### 8.3.1 Student Use Cases
- **UC-STU-001**: Register Account
- **UC-STU-002**: Authenticate Login
- **UC-STU-003**: Scan Ride QR Code
- **UC-STU-004**: View Ride History
- **UC-STU-005**: Submit Incident Report
- **UC-STU-006**: Update Profile Information

#### 8.3.2 Driver Use Cases
- **UC-DRV-001**: Authenticate Login
- **UC-DRV-002**: Generate QR Code
- **UC-DRV-003**: View Ride History
- **UC-DRV-004**: View Reports and Feedback
- **UC-DRV-005**: Update Contact Information

#### 8.3.3 Administrator Use Cases
- **UC-ADM-001**: Authenticate with Role-Based Access
- **UC-ADM-002**: Manage Student Accounts
- **UC-ADM-003**: Register and Manage Drivers
- **UC-ADM-004**: Handle Incident Reports
- **UC-ADM-005**: Monitor Ride Activities
- **UC-ADM-006**: Generate Analytics Reports
- **UC-ADM-007**: Apply Security Controls

### 8.4 System Integration Points

```mermaid
graph LR
    App[Mobile Application]
    Firebase[Firebase Backend]
    Admin[Admin Dashboard]
    University[University Systems]
    
    App <--> Firebase
    Admin <--> Firebase
    Firebase <--> University
```

---

## 9. Appendices

### 9.1 Glossary

| Term | Definition |
|------|------------|
| **Keke** | Commercial tricycle used for campus transportation |
| **Matriculation Number** | Unique student identification number |
| **QR Code** | Quick Response code for ride logging |
| **NFC** | Near Field Communication technology |
| **Firebase** | Google's cloud platform for backend services |

### 9.2 References

- University of Jos Transportation Policy Guidelines
- Firebase Documentation and Service Level Agreements
- .NET MAUI Platform Requirements
- Mobile Security Best Practices

---

*This requirements specification document serves as the foundation for the Campus Safe Ride system development and implementation.*